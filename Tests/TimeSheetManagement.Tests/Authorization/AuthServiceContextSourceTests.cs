using System.Net;
using System.Text;
using BuildingBlocks.Authorization.Enforcement;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// The HTTP contract with the Auth service: the JSON shapes its endpoints return (see the Java
/// InternalAuthorizationController / OAuthTokenController tests), the client authentication, and the failure rules.
/// </summary>
public sealed class AuthServiceContextSourceTests
{
    private const string UserId = "6f1c2a0e-4b7d-4c3e-9a51-0d2b7e9c1a11";

    private sealed class StubHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        public List<string> Bodies { get; } = new();
        public Func<HttpRequestMessage, int, HttpResponseMessage> Respond { get; set; } = (_, _) => new HttpResponseMessage(HttpStatusCode.NotFound);
        private int _count;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Bodies.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            return Respond(request, ++_count);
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
            ClientId = "core-platform", ClientSecret = "s3cr+t:/x", ServiceBaseUrl = "http://auth.local:8080"
        };
        public PolicyEnforcementOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<PolicyEnforcementOptions, string?> listener) => null;
    }

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static (AuthServiceContextSource Source, StubHandler Handler) Create(Func<HttpRequestMessage, int, HttpResponseMessage> respond)
    {
        var handler = new StubHandler { Respond = respond };
        var clients = new StubClients(handler);
        var options = new Monitor();
        var tokens = new ServiceTokenProvider(clients, options, TimeProvider.System);
        return (new AuthServiceContextSource(clients, tokens, options), handler);
    }

    private static HttpResponseMessage TokenOrApi(HttpRequestMessage request, string apiJson, HttpStatusCode apiStatus = HttpStatusCode.OK) =>
        request.RequestUri!.AbsolutePath == "/oauth2/token"
            ? Json("{\"access_token\":\"svc-token\",\"token_type\":\"Bearer\",\"expires_in\":300,\"scope\":\"authz.context.read authz.version.read\"}")
            : Json(apiJson, apiStatus);

    [Fact]
    public async Task VersionAndContextAreReadWithAServiceTokenObtainedByClientCredentials()
    {
        var (source, handler) = Create((request, _) => request.RequestUri!.AbsolutePath switch
        {
            "/internal/authz/tenants/tenant-a/version" => TokenOrApi(request, "{\"tenantId\":\"tenant-a\",\"version\":42}"),
            "/internal/authz/context" => TokenOrApi(request,
                $"{{\"tenantId\":\"tenant-a\",\"userId\":\"{UserId}\",\"version\":42,\"userActive\":true,\"tenantActive\":true," +
                "\"permissions\":[\"TIMESHEET.ACCESS\",\"TIMESHEET.VIEW\"],\"roles\":[\"TEACHER\"]}"),
            _ => TokenOrApi(request, "{}")
        });

        Assert.Equal(42, await source.GetTenantVersionAsync("tenant-a", CancellationToken.None));
        var subject = SecuredApiFactory.Token();
        var context = await source.GetContextAsync(subject, CancellationToken.None);

        Assert.Equal(Guid.Parse(UserId), context.UserId);
        Assert.Equal(42, context.Version);
        Assert.True(context.Has("TIMESHEET.VIEW"));

        var token = handler.Requests[0];
        Assert.Equal("/oauth2/token", token.RequestUri!.AbsolutePath);
        Assert.Equal("Basic", token.Headers.Authorization!.Scheme);
        // RFC 6749 2.3.1: both parts form-encoded before Basic encoding.
        Assert.Equal("core-platform:s3cr%2Bt%3A%2Fx", Encoding.UTF8.GetString(Convert.FromBase64String(token.Headers.Authorization.Parameter!)));
        Assert.Contains("grant_type=client_credentials", handler.Bodies[0]);
        Assert.Contains("scope=authz.context.read+authz.version.read", handler.Bodies[0]);

        Assert.Equal(3, handler.Requests.Count); // one token, reused for both calls
        Assert.All(handler.Requests.Skip(1), r => Assert.Equal("Bearer svc-token", r.Headers.Authorization!.ToString()));
        Assert.Contains("\"subjectToken\":\"" + subject + "\"", handler.Bodies[2]);
    }

    [Fact]
    public async Task ARefusedSubjectIsNotAnOutage()
    {
        var (source, _) = Create((request, _) => TokenOrApi(request, "{\"error\":\"invalid_subject_token\"}", HttpStatusCode.BadRequest));
        await Assert.ThrowsAsync<SubjectRejectedException>(() => source.GetContextAsync("x", CancellationToken.None));
    }

    [Fact]
    public async Task AnswersForAnotherTenantOrIncompleteAnswersAreRejected()
    {
        var (other, _) = Create((request, _) => TokenOrApi(request, "{\"tenantId\":\"tenant-b\",\"version\":1}"));
        await Assert.ThrowsAnyAsync<Exception>(() => other.GetTenantVersionAsync("tenant-a", CancellationToken.None));

        var (incomplete, _) = Create((request, _) => TokenOrApi(request, "{\"tenantId\":\"tenant-a\",\"version\":1}"));
        await Assert.ThrowsAnyAsync<Exception>(() => incomplete.GetContextAsync("x", CancellationToken.None));

        var (failing, _) = Create((request, _) => TokenOrApi(request, "{}", HttpStatusCode.InternalServerError));
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => failing.GetTenantVersionAsync("tenant-a", CancellationToken.None));
    }

    [Fact]
    public async Task A401RetriesOnceWithANewServiceToken()
    {
        var apiCalls = 0;
        var (source, handler) = Create((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath == "/oauth2/token") return TokenOrApi(request, "");
            return ++apiCalls == 1 ? new HttpResponseMessage(HttpStatusCode.Unauthorized) : Json("{\"tenantId\":\"tenant-a\",\"version\":3}");
        });
        Assert.Equal(3, await source.GetTenantVersionAsync("tenant-a", CancellationToken.None));
        Assert.Equal(2, handler.Requests.Count(r => r.RequestUri!.AbsolutePath == "/oauth2/token"));
    }

    [Fact]
    public async Task TenantIdsAreEscapedInThePath()
    {
        var (source, handler) = Create((request, _) => TokenOrApi(request, "{\"tenantId\":\"a/b\",\"version\":1}"));
        await source.GetTenantVersionAsync("a/b", CancellationToken.None);
        Assert.Contains(handler.Requests, r => r.RequestUri!.AbsoluteUri.EndsWith("/internal/authz/tenants/a%2Fb/version"));
    }
}
