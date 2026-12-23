using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// Calls the Auth service's internal authorization API with this API's own service token (client_credentials).
/// The HTTP client has short timeouts (1 s connect, 2 s total), so an unreachable Auth service fails fast and the
/// request is denied rather than held. Tokens are never logged.
/// </summary>
public sealed class AuthServiceContextSource : IAuthorizationContextSource
{
    public const string HttpClientName = "auth-service-authz";

    private readonly IHttpClientFactory _httpClients;
    private readonly ServiceTokenProvider _tokens;
    private readonly IOptionsMonitor<PolicyEnforcementOptions> _options;

    public AuthServiceContextSource(IHttpClientFactory httpClients, ServiceTokenProvider tokens, IOptionsMonitor<PolicyEnforcementOptions> options)
    {
        _httpClients = httpClients;
        _tokens = tokens;
        _options = options;
    }

    private sealed record VersionResponse(
        [property: JsonPropertyName("tenantId")] string TenantId,
        [property: JsonPropertyName("version")] long Version);

    private sealed record ContextResponse(
        [property: JsonPropertyName("tenantId")] string TenantId,
        [property: JsonPropertyName("userId")] Guid UserId,
        [property: JsonPropertyName("version")] long Version,
        [property: JsonPropertyName("userActive")] bool UserActive,
        [property: JsonPropertyName("tenantActive")] bool TenantActive,
        [property: JsonPropertyName("permissions")] string[]? Permissions,
        [property: JsonPropertyName("roles")] string[]? Roles,
        [property: JsonPropertyName("unitPermissions")] Dictionary<string, string[]>? UnitPermissions);

    public async Task<long> GetTenantVersionAsync(string tenantId, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            () => new HttpRequestMessage(HttpMethod.Get, $"internal/authz/tenants/{Uri.EscapeDataString(tenantId)}/version"),
            cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken)
                   ?? throw new InvalidOperationException("Empty version response.");
        if (!string.Equals(body.TenantId, tenantId, StringComparison.Ordinal) || body.Version < 0)
            throw new InvalidOperationException("The version response is for another tenant or invalid.");
        return body.Version;
    }

    public async Task<AuthorizationContextSnapshot> GetContextAsync(string subjectToken, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "internal/authz/context")
            {
                Content = JsonContent.Create(new { subjectToken })
            },
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest)
            throw new SubjectRejectedException("The Auth service refused the subject token.");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ContextResponse>(cancellationToken)
                   ?? throw new InvalidOperationException("Empty context response.");
        if (string.IsNullOrWhiteSpace(body.TenantId) || body.UserId == Guid.Empty || body.Version < 0)
            throw new InvalidOperationException("The context response is incomplete.");

        return new AuthorizationContextSnapshot(
            body.TenantId, body.UserId, body.Version, body.UserActive, body.TenantActive,
            new HashSet<string>(body.Permissions ?? Array.Empty<string>(), StringComparer.Ordinal),
            body.Roles ?? Array.Empty<string>(),
            UnitsOf(body.UnitPermissions));
    }

    /// <summary>
    /// Roles held in one unit (HR extension). Absent from an Auth service without units: then nothing is held in a
    /// unit, which is the behaviour before units. A key that is not a unit id is refused as a malformed answer.
    /// </summary>
    private static IReadOnlyDictionary<Guid, IReadOnlySet<string>> UnitsOf(Dictionary<string, string[]>? centers)
    {
        if (centers == null || centers.Count == 0) return AuthorizationContextSnapshot.NoUnits;
        var result = new Dictionary<Guid, IReadOnlySet<string>>();
        foreach (var (key, codes) in centers)
        {
            if (!Guid.TryParse(key, out var orgUnitId))
                throw new InvalidOperationException("The context response names an invalid center.");
            result[orgUnitId] = new HashSet<string>(codes ?? Array.Empty<string>(), StringComparer.Ordinal);
        }
        return result;
    }

    /// <summary>Sends with the service token; a 401 (e.g. the Auth service rotated its key) retries once with a new token.</summary>
    private async Task<HttpResponseMessage> SendAsync(Func<HttpRequestMessage> build, CancellationToken cancellationToken)
    {
        var client = _httpClients.CreateClient(HttpClientName);
        client.BaseAddress ??= new Uri(_options.CurrentValue.ServiceBaseUrl!.TrimEnd('/') + "/");
        for (var attempt = 0; ; attempt++)
        {
            var token = await _tokens.GetAsync(forceNew: attempt > 0, cancellationToken);
            using var request = build();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode != HttpStatusCode.Unauthorized || attempt > 0) return response;
            response.Dispose();
        }
    }
}

/// <summary>
/// This API's service tokens for the Auth service (client_credentials, HTTP Basic), one per scope set. Each is cached
/// in memory until shortly before it expires; at most one token request runs at a time. Singleton.
/// <para>
/// The authorization scopes and the directory scope are separate tokens on purpose: the Auth service refuses a token
/// request that names a scope the client is not allowed, so a client not yet allowed directory.read must not lose
/// authorization (every request) along with the directory.
/// </para>
/// </summary>
public sealed class ServiceTokenProvider
{
    /// <summary>Scopes of the authorization calls (context and policy version).</summary>
    public const string Scopes = "authz.context.read authz.version.read";

    /// <summary>Scope of the user directory (/internal/directory/**).</summary>
    public const string DirectoryScopes = "directory.read";

    private readonly IHttpClientFactory _httpClients;
    private readonly IOptionsMonitor<PolicyEnforcementOptions> _options;
    private readonly TimeProvider _clock;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly Dictionary<string, (string Token, DateTimeOffset RenewAt)> _tokens = new(StringComparer.Ordinal);

    public ServiceTokenProvider(IHttpClientFactory httpClients, IOptionsMonitor<PolicyEnforcementOptions> options, TimeProvider clock)
    {
        _httpClients = httpClients;
        _options = options;
        _clock = clock;
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);

    /// <summary>A token with the authorization scopes.</summary>
    public Task<string> GetAsync(bool forceNew, CancellationToken cancellationToken) => GetAsync(Scopes, forceNew, cancellationToken);

    /// <summary>A token with exactly <paramref name="scopes"/> (space-separated).</summary>
    public async Task<string> GetAsync(string scopes, bool forceNew, CancellationToken cancellationToken)
    {
        if (!forceNew && TryCached(scopes, out var cached)) return cached;

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (!forceNew && TryCached(scopes, out var current)) return current;

            var options = _options.CurrentValue;
            var client = _httpClients.CreateClient(AuthServiceContextSource.HttpClientName);
            client.BaseAddress ??= new Uri(options.ServiceBaseUrl!.TrimEnd('/') + "/");
            using var request = new HttpRequestMessage(HttpMethod.Post, "oauth2/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["scope"] = scopes
                })
            };
            // RFC 6749 §2.3.1: id and secret are form-encoded before Basic encoding.
            var credentials = Uri.EscapeDataString(options.ClientId!) + ":" + Uri.EscapeDataString(options.ClientSecret!);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials)));

            using var response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
            if (body == null || string.IsNullOrWhiteSpace(body.AccessToken) || body.ExpiresIn <= 0)
                throw new InvalidOperationException("The token response is incomplete.");

            var lifetime = TimeSpan.FromSeconds(body.ExpiresIn);
            var margin = TimeSpan.FromSeconds(Math.Min(30, body.ExpiresIn / 2.0));
            lock (_tokens) _tokens[scopes] = (body.AccessToken, _clock.GetUtcNow() + lifetime - margin);
            return body.AccessToken;
        }
        finally
        {
            _lock.Release();
        }
    }

    private bool TryCached(string scopes, out string token)
    {
        lock (_tokens)
        {
            if (_tokens.TryGetValue(scopes, out var entry) && _clock.GetUtcNow() < entry.RenewAt)
            {
                token = entry.Token;
                return true;
            }
        }
        token = string.Empty;
        return false;
    }
}
