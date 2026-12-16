using System.Net;
using System.Text;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Infrastructure.Identity;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// The user directory is read from the auth service's internal API (see the Java InternalDirectoryTest for the server
/// side): its own token scope, one tenant per call, and every failure reported as unavailable (503), never as "nobody".
/// </summary>
public sealed class AuthServiceUserDirectoryTests
{
    private const string Tenant = "tenant-a";
    private static readonly Guid An = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Binh = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private sealed class StubHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        public List<string> Bodies { get; } = new();
        public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Bodies.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            return Respond(request);
        }
    }

    private sealed class StubClients : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public StubClients(HttpMessageHandler handler) => _handler = handler;
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private sealed class Monitor : Microsoft.Extensions.Options.IOptionsMonitor<PolicyEnforcementOptions>
    {
        public PolicyEnforcementOptions CurrentValue { get; } = new()
        {
            ClientId = "core-platform", ClientSecret = "secret", ServiceBaseUrl = "http://auth.local:8080"
        };
        public PolicyEnforcementOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<PolicyEnforcementOptions, string?> listener) => null;
    }

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Token(string value) => Json($"{{\"access_token\":\"{value}\",\"expires_in\":300}}");

    private const string TwoUsers =
        "[{\"id\":\"11111111-1111-1111-1111-111111111111\",\"username\":\"an\",\"email\":\"an@x\",\"firstName\":\"An\",\"lastName\":\"Nguyễn\"}," +
        "{\"id\":\"22222222-2222-2222-2222-222222222222\",\"username\":\"binh\",\"email\":null,\"firstName\":null,\"lastName\":null}]";

    private static (AuthServiceUserDirectory Directory, StubHandler Handler) Create(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new StubHandler { Respond = respond };
        var clients = new StubClients(handler);
        var options = new Monitor();
        return (new AuthServiceUserDirectory(clients, new ServiceTokenProvider(clients, options, TimeProvider.System), options), handler);
    }

    private static HttpResponseMessage TokenOr(HttpRequestMessage request, Func<HttpResponseMessage> otherwise) =>
        request.RequestUri!.AbsolutePath == "/oauth2/token" ? Token("dir-token") : otherwise();

    [Fact]
    public async Task UsesItsOwnDirectoryScopedTokenAndOneTenant()
    {
        var (directory, handler) = Create(r => TokenOr(r, () => Json(TwoUsers)));

        var users = await directory.GetByPermissionAsync(Tenant, "TIMESHEET.SUBMIT", includeAdministrators: true);

        Assert.Contains("scope=directory.read", handler.Bodies[0]);
        Assert.DoesNotContain("authz.context.read", handler.Bodies[0]);
        var call = handler.Requests[1];
        Assert.Equal("Bearer dir-token", call.Headers.Authorization!.ToString());
        Assert.Equal("/internal/directory/tenants/tenant-a/users", call.RequestUri!.AbsolutePath);
        Assert.Equal("?permission=TIMESHEET.SUBMIT&includeAdministrators=true", call.RequestUri.Query);
        Assert.Equal(new[] { ("an", "An Nguyễn", "an@x"), ("binh", "binh", "") },
            users.Select(u => (u.Username, u.DisplayName, u.Email)).ToArray());
    }

    [Fact]
    public async Task LooksUpIdsWithOnePostAndSkipsTheCallWhenThereIsNothingToAsk()
    {
        var (directory, handler) = Create(r => TokenOr(r, () => Json(TwoUsers)));

        Assert.Empty(await directory.GetByIdsAsync(Tenant, Array.Empty<Guid>()));
        Assert.Empty(await directory.GetByRolesAsync(Tenant, Array.Empty<string>()));
        Assert.Empty(handler.Requests);

        await directory.GetByIdsAsync(Tenant, new[] { An, Binh, An });
        var call = handler.Requests.Last();
        Assert.Equal(HttpMethod.Post, call.Method);
        Assert.Equal("/internal/directory/tenants/tenant-a/users/lookup", call.RequestUri!.AbsolutePath);
        Assert.Equal($"{{\"ids\":[\"{An}\",\"{Binh}\"]}}", handler.Bodies.Last());
    }

    [Fact]
    public async Task AMissingUserIsNullNotAnError()
    {
        var (directory, _) = Create(r => TokenOr(r, () => Json("{\"error\":\"not_found\"}", HttpStatusCode.NotFound)));
        Assert.Null(await directory.FindByIdAsync(Tenant, An));
    }

    [Fact]
    public async Task RolesKeepTheirCodeAndName()
    {
        var (directory, handler) = Create(r => TokenOr(r, () => Json("[{\"code\":\"TEACHER\",\"name\":\"Giáo viên\"}]")));
        var roles = await directory.GetRolesAsync(Tenant);
        Assert.Equal(new DirectoryRole("TEACHER", "Giáo viên"), Assert.Single(roles));
        Assert.Equal("/internal/directory/tenants/tenant-a/roles", handler.Requests.Last().RequestUri!.AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden)]       // the client lacks directory.read on the auth service
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task AnyFailureIsUnavailableNeverAnEmptyList(HttpStatusCode status)
    {
        var (directory, _) = Create(r => TokenOr(r, () => Json("{}", status)));
        await Assert.ThrowsAsync<UserDirectoryUnavailableException>(() => directory.GetAllAsync(Tenant));
    }

    [Fact]
    public async Task ARefusedTokenOrAnUnreachableServiceIsUnavailable()
    {
        var (refused, _) = Create(r => r.RequestUri!.AbsolutePath == "/oauth2/token"
            ? Json("{\"error\":\"invalid_scope\"}", HttpStatusCode.BadRequest)
            : Json(TwoUsers));
        await Assert.ThrowsAsync<UserDirectoryUnavailableException>(() => refused.GetAllAsync(Tenant));

        var (down, _) = Create(_ => throw new HttpRequestException("connection refused"));
        await Assert.ThrowsAsync<UserDirectoryUnavailableException>(() => down.GetAllAsync(Tenant));
    }

    [Fact]
    public async Task A401GetsANewTokenOnce()
    {
        var calls = 0;
        var tokens = 0;
        var (directory, handler) = Create(r => r.RequestUri!.AbsolutePath == "/oauth2/token"
            ? Token("t" + ++tokens)
            : ++calls == 1 ? new HttpResponseMessage(HttpStatusCode.Unauthorized) : Json(TwoUsers));

        Assert.Equal(2, (await directory.GetAllAsync(Tenant)).Count);
        Assert.Equal(2, handler.Requests.Count(r => r.RequestUri!.AbsolutePath == "/oauth2/token"));
        Assert.Equal("Bearer t2", handler.Requests.Last().Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task ATenantIsAlwaysRequired()
    {
        var (directory, handler) = Create(r => TokenOr(r, () => Json(TwoUsers)));
        await Assert.ThrowsAsync<ArgumentException>(() => directory.GetAllAsync(" "));
        Assert.Empty(handler.Requests);
    }
}
