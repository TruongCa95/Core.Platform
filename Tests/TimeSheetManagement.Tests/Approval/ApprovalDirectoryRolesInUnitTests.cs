using System.Net;
using System.Text;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Infrastructure.Identity;
using Xunit;

namespace TimeSheetManagement.Tests.Approval;

/// <summary>The role-in-unit lookup the approval resolver relies on: one tenant, roles and unit in the query, failures are 503 never "nobody".</summary>
public sealed class ApprovalDirectoryRolesInUnitTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(Respond(request));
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
        public PolicyEnforcementOptions CurrentValue { get; } = new() { ClientId = "core-platform", ClientSecret = "secret", ServiceBaseUrl = "http://auth.local:8080" };
        public PolicyEnforcementOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<PolicyEnforcementOptions, string?> listener) => null;
    }

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static AuthServiceUserDirectory Create(StubHandler handler)
    {
        var clients = new StubClients(handler);
        var options = new Monitor();
        return new AuthServiceUserDirectory(clients, new ServiceTokenProvider(clients, options, TimeProvider.System), options);
    }

    [Fact]
    public async Task AsksForTheRolesInTheUnitOfOneTenant()
    {
        var handler = new StubHandler
        {
            Respond = r => r.RequestUri!.AbsolutePath == "/oauth2/token" ? Json("{\"access_token\":\"t\",\"expires_in\":300}")
                : Json("[{\"id\":\"11111111-1111-1111-1111-111111111111\",\"username\":\"an\",\"email\":\"an@x\",\"firstName\":\"An\",\"lastName\":\"N\"}]")
        };
        var unit = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var users = await Create(handler).GetByRolesInUnitAsync("tenant-a", new[] { "APPROVER", "APPROVER", "LEAD" }, unit);
        Assert.Single(users);
        var call = handler.Requests[^1];
        Assert.Equal("/internal/directory/tenants/tenant-a/users", call.RequestUri!.AbsolutePath);
        Assert.Contains("roles=APPROVER%2CLEAD", call.RequestUri.Query);
        Assert.Contains("orgUnitId=33333333-3333-3333-3333-333333333333", call.RequestUri.Query);
    }

    [Fact]
    public async Task NoRolesMeansNoCallAndNoUsers()
    {
        var handler = new StubHandler();
        Assert.Empty(await Create(handler).GetByRolesInUnitAsync("tenant-a", Array.Empty<string>(), Guid.NewGuid()));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task AFailureIsReportedAsUnavailableNeverAsNobody()
    {
        var handler = new StubHandler
        {
            Respond = r => r.RequestUri!.AbsolutePath == "/oauth2/token" ? Json("{\"access_token\":\"t\",\"expires_in\":300}") : new HttpResponseMessage(HttpStatusCode.InternalServerError)
        };
        await Assert.ThrowsAsync<UserDirectoryUnavailableException>(() => Create(handler).GetByRolesInUnitAsync("tenant-a", new[] { "R" }, Guid.NewGuid()));
    }
}
