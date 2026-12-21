using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace TimeSheetManagement.Tests.Security;

/// <summary>
/// Phase S security regression suite for the Core Platform API (T-S-* tests). A required CI gate for the hotfix.
/// </summary>
[Collection(PhaseSCollection.Name)]
public sealed class PhaseSSecurityTests : IClassFixture<SecuredApiFactory>
{
    // An endpoint that needs nothing but authorization; once authorized it reaches the (unreachable) database.
    private const string ProbePath = "/api/Notifications";

    private readonly SecuredApiFactory _factory;

    public PhaseSSecurityTests(SecuredApiFactory factory) => _factory = factory;

    // ------------------------------------------------------------------ T-S-E9 / T-S-E10

    [Fact]
    public async Task EveryEndpointRejectsAnonymousCallers_TSE9()
    {
        var client = _factory.CreateClient();
        var endpoints = ApiEndpoints().ToList();
        Assert.True(endpoints.Count > 30, $"Expected the full API surface, found {endpoints.Count} endpoints.");

        var failures = new List<string>();
        foreach (var (method, path) in endpoints)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method is "POST" or "PUT") request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
            var response = await client.SendAsync(request);
            if (response.StatusCode != HttpStatusCode.Unauthorized) failures.Add($"{method} {path} -> {(int)response.StatusCode}");
        }

        Assert.True(failures.Count == 0, "Endpoints reachable without a token:\n" + string.Join("\n", failures));
    }

    [Fact]
    public void NoEndpointAllowsAnonymousAccess_TSE10()
    {
        // Approved anonymous list for Phase S: empty (Swagger is served by middleware, in Development only).
        var anonymous = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() != null)
            .Select(e => e.DisplayName)
            .ToList();
        Assert.Empty(anonymous);
    }

    // ------------------------------------------------------------------ token validation (T-S-V3, T-S-K2/K4)

    public static IEnumerable<object[]> InvalidTokens()
    {
        using var otherKey = RSA.Create(2048);
        var otherKeyToken = SecuredApiFactory.Token(key: otherKey);
        return new List<object[]>
        {
            new object[] { "wrong issuer", SecuredApiFactory.Token(issuer: "https://evil.example") },
            new object[] { "wrong audience", SecuredApiFactory.Token(audience: "other-api") },
            new object[] { "expired", SecuredApiFactory.Token(expires: DateTime.UtcNow.AddMinutes(-2)) },
            new object[] { "not yet valid", SecuredApiFactory.Token(notBefore: DateTime.UtcNow.AddMinutes(5), expires: DateTime.UtcNow.AddMinutes(10)) },
            new object[] { "RS384", SecuredApiFactory.Token(algorithm: SecurityAlgorithms.RsaSha384) },
            new object[] { "HS256 signed with the public key", SecuredApiFactory.Hs256Token() },
            new object[] { "alg none", SecuredApiFactory.UnsignedToken() },
            new object[] { "compromised key id", SecuredApiFactory.Token(kid: SecuredApiFactory.CompromisedKid) },
            new object[] { "unknown key", otherKeyToken },
            new object[] { "garbage", "not-a-jwt" },
        };
    }

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public async Task InvalidTokensAreRejected_TSV3_TSK2_TSK4(string description, string token)
    {
        var response = await Get(ProbePath, token);
        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{description}: {(int)response.StatusCode}");
    }

    [Fact]
    public async Task TokenWithoutTenantIsForbidden_TSV4()
    {
        var response = await Get(ProbePath, SecuredApiFactory.Token(tenantId: null));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ValidTokenPassesAuthorization_TSK7()
    {
        var response = await Get(ProbePath, SecuredApiFactory.Token());
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ------------------------------------------------------------------ interim tenant restriction (T-S-T1)

    [Fact]
    public async Task TenantOutsideTheAllowListIsForbidden_TST1()
    {
        var other = await Get(ProbePath, SecuredApiFactory.Token(tenantId: SecuredApiFactory.OtherTenant));
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);

        // [Authorize]-only controllers use the same policy.
        var closing = await Get("/api/TimesheetClosing/status?year=2026&month=1",
            SecuredApiFactory.Token(tenantId: SecuredApiFactory.OtherTenant));
        Assert.Equal(HttpStatusCode.Forbidden, closing.StatusCode);
    }

    [Theory]
    [InlineData("Production")]
    // Development too: an unconfigured local API must not serve every tenant the data of one.
    [InlineData("Development")]
    public void ApiRefusesToStartWithoutTenantAllowList(string environment)
    {
        using var factory = new SecuredApiFactory(environment, Array.Empty<string>());
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("InterimAllowedTenantIds", Flatten(error));
    }

    // ------------------------------------------------------------------ errors, CORS, logs (T-S-R1, C1/C2, R2)

    [Fact]
    public async Task ServerErrorsDoNotLeakInternals_TSR1()
    {
        // Authorized, so the request reaches the database, which is unreachable in this test host.
        var response = await Get(ProbePath, SecuredApiFactory.Token());
        var body = await response.Content.ReadAsStringAsync();

        Assert.True((int)response.StatusCode >= 400, body);
        Assert.Contains("correlationId", body);
        foreach (var leak in new[] { "MySql", "server=", "127.0.0.1", "Exception", " at ", "Unable to connect" })
        {
            Assert.DoesNotContain(leak, body, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task CorsAllowsOnlyTheConfiguredFrontend_TSC1_TSC2()
    {
        var client = _factory.CreateClient();

        using var evil = Preflight("https://evil.example");
        var denied = await client.SendAsync(evil);
        Assert.False(denied.Headers.Contains("Access-Control-Allow-Origin"));

        using var frontend = Preflight(SecuredApiFactory.FrontendOrigin);
        var allowed = await client.SendAsync(frontend);
        Assert.Equal(SecuredApiFactory.FrontendOrigin, allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task TokensAreNeverLogged_TSR2()
    {
        var rejected = SecuredApiFactory.Token(issuer: "https://evil.example");
        var accepted = SecuredApiFactory.Token();
        await Get(ProbePath, rejected);
        await Get(ProbePath, accepted);

        var logs = string.Join("\n", _factory.LogMessages);
        Assert.DoesNotContain(rejected, logs);
        Assert.DoesNotContain(accepted, logs);
        Assert.DoesNotContain(accepted[..40], logs);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<HttpResponseMessage> Get(string path, string token)
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/TimeSheets");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return request;
    }

    /// <summary>Every controller action, with route parameters filled in.</summary>
    private IEnumerable<(string Method, string Path)> ApiEndpoints()
    {
        var sample = Guid.NewGuid().ToString();
        foreach (var endpoint in _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? new[] { "GET" };
            var path = "/" + string.Join("/", endpoint.RoutePattern.PathSegments.Select(segment =>
                string.Concat(segment.Parts.Select(part => part switch
                {
                    Microsoft.AspNetCore.Routing.Patterns.RoutePatternLiteralPart literal => literal.Content,
                    Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart => sample,
                    _ => string.Empty
                }))));
            foreach (var method in methods)
            {
                yield return (method, path);
            }
        }
    }

    private static string Flatten(Exception error)
    {
        var messages = new List<string>();
        for (var e = error; e != null; e = e.InnerException) messages.Add(e.Message);
        return string.Join(" | ", messages);
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PhaseSCollection
{
    public const string Name = "Phase S security";
}
