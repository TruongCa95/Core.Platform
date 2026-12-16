using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using BuildingBlocks.Identity;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace TimeSheetManagement.Tests.Security;

/// <summary>
/// Phase 1: the API accepts only user access tokens (typ at+jwt) whose subject is the user id and whose only
/// audience is core-platform-api, and identifies the caller by that id, never by username.
/// </summary>
[Collection(PhaseSCollection.Name)]
public sealed class PhaseOneIdentityTests : IClassFixture<SecuredApiFactory>
{
    private const string ProbePath = "/api/Notifications";

    private readonly SecuredApiFactory _factory;

    public PhaseOneIdentityTests(SecuredApiFactory factory) => _factory = factory;

    public static IEnumerable<object[]> TokensOfTheWrongShape()
    {
        yield return new object[] { "typ JWT (not an access token)", SecuredApiFactory.Token(tokenType: "JWT") };
        yield return new object[] { "username as subject", SecuredApiFactory.Token(subject: "teacher-a") };
        yield return new object[] { "service token (client_id)", SecuredApiFactory.Token(
            extraClaims: new Dictionary<string, object> { ["client_id"] = "core-platform", ["scope"] = "authz.context.read" }) };
        yield return new object[] { "admin audience", SecuredApiFactory.Token(audience: "auth-api") };
        yield return new object[] { "internal audience", SecuredApiFactory.Token(audience: "auth-internal-api") };
        yield return new object[] { "two audiences", SecuredApiFactory.Token(
            audiences: new[] { SecuredApiFactory.Audience, "auth-api" }) };
    }

    [Theory]
    [MemberData(nameof(TokensOfTheWrongShape))]
    public async Task TokensOfTheWrongShapeAreRejected(string description, string token)
    {
        var response = await Get(ProbePath, token);
        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{description}: {(int)response.StatusCode}");
    }

    [Fact]
    public async Task AUserAccessTokenForTheBusinessApiIsAccepted()
    {
        var response = await Get(ProbePath, SecuredApiFactory.Token());
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CurrentUserIsTheTokenSubject()
    {
        var userId = Guid.NewGuid();
        var user = await CurrentUserFrom(
            new Claim("sub", userId.ToString()),
            new Claim("preferred_username", "teacher-a"),
            new Claim("tenant_id", SecuredApiFactory.AllowedTenant),
            new Claim("email", "teacher-a@example.com"),
            new Claim("role", "TEACHER"));

        Assert.Equal(userId, user.UserId);
        Assert.Equal("teacher-a", user.Username);
        Assert.Equal(SecuredApiFactory.AllowedTenant, user.TenantId);
    }

    [Fact]
    public async Task AUsernameIsNeverTurnedIntoAUserId()
    {
        // Such a token cannot pass authentication; even so, the service must not resolve a username to an id.
        var user = await CurrentUserFrom(
            new Claim("sub", "teacher-a"),
            new Claim("tenant_id", SecuredApiFactory.AllowedTenant));
        Assert.Null(user.UserId);
    }

    [Fact]
    public async Task AnAnonymousRequestHasNoUser()
    {
        var service = new CurrentUserService(new HttpContextAccessor { HttpContext = new DefaultHttpContext() });
        var user = await service.GetAsync();
        Assert.Null(user.UserId);
        Assert.Equal(string.Empty, user.TenantId);
    }

    private static Task<CurrentUser> CurrentUserFrom(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, "Bearer", "preferred_username", "role");
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        return new CurrentUserService(new HttpContextAccessor { HttpContext = http }).GetAsync();
    }

    private async Task<HttpResponseMessage> Get(string path, string token)
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }
}
