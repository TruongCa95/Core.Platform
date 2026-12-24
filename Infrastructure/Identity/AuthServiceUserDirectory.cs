using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Microsoft.Extensions.Options;

namespace Infrastructure.Identity
{
    /// <summary>
    /// The user directory, read from the auth service's internal API (/internal/directory/**, scope directory.read)
    /// with this API's own service token. The Core API never reads the auth tables: "who holds a permission" is answered
    /// by the same rule the auth service authorizes with, and the auth database can be split off without changes here.
    /// Uses the auth-service HTTP client (short timeouts); any failure becomes <see cref="UserDirectoryUnavailableException"/> (503).
    /// </summary>
    public sealed class AuthServiceUserDirectory : IUserDirectory
    {
        private readonly IHttpClientFactory _httpClients;
        private readonly ServiceTokenProvider _tokens;
        private readonly IOptionsMonitor<PolicyEnforcementOptions> _options;

        public AuthServiceUserDirectory(IHttpClientFactory httpClients, ServiceTokenProvider tokens, IOptionsMonitor<PolicyEnforcementOptions> options)
        {
            _httpClients = httpClients;
            _tokens = tokens;
            _options = options;
        }

        private sealed record UserResponse(
            [property: JsonPropertyName("id")] Guid Id,
            [property: JsonPropertyName("username")] string? Username,
            [property: JsonPropertyName("email")] string? Email,
            [property: JsonPropertyName("firstName")] string? FirstName,
            [property: JsonPropertyName("lastName")] string? LastName);

        private sealed record RoleResponse(
            [property: JsonPropertyName("code")] string? Code,
            [property: JsonPropertyName("name")] string? Name);

        private sealed record OrgUnitResponse(
            [property: JsonPropertyName("id")] Guid Id,
            [property: JsonPropertyName("code")] string? Code,
            [property: JsonPropertyName("name")] string? Name,
            [property: JsonPropertyName("active")] bool Active,
            [property: JsonPropertyName("parentId")] Guid? ParentId,
            [property: JsonPropertyName("typeName")] string? TypeName,
            [property: JsonPropertyName("canOwnData")] bool CanOwnData = false);

        public async Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default)
        {
            using var response = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, $"{Tenant(tenantId)}/users/{id}"), cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            var user = await ReadAsync<UserResponse>(response, cancellationToken);
            return ToUser(user);
        }

        public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) =>
            GetUsersAsync($"{Tenant(tenantId)}/users", cancellationToken);

        public async Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0) return Array.Empty<DirectoryUser>();
            using var response = await SendAsync(() => new HttpRequestMessage(HttpMethod.Post, $"{Tenant(tenantId)}/users/lookup")
            {
                Content = JsonContent.Create(new { ids = ids.Distinct().Select(i => i.ToString()) })
            }, cancellationToken);
            return ToUsers(await ReadAsync<List<UserResponse>>(response, cancellationToken));
        }

        public async Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            using var response = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, $"{Tenant(tenantId)}/roles"), cancellationToken);
            var roles = await ReadAsync<List<RoleResponse>>(response, cancellationToken);
            return roles.Where(r => !string.IsNullOrEmpty(r.Code))
                .Select(r => new DirectoryRole(r.Code!, r.Name ?? r.Code!))
                .ToList();
        }

        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) =>
            GetUsersAsync($"{Tenant(tenantId)}/users?permission={Uri.EscapeDataString(permission)}" +
                          (includeAdministrators ? "&includeAdministrators=true" : string.Empty), cancellationToken);

        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators,
            Guid? orgUnitId, CancellationToken cancellationToken = default) =>
            GetUsersAsync($"{Tenant(tenantId)}/users?permission={Uri.EscapeDataString(permission)}" +
                          (includeAdministrators ? "&includeAdministrators=true" : string.Empty) +
                          (orgUnitId.HasValue ? $"&orgUnitId={orgUnitId.Value:D}" : string.Empty), cancellationToken);

        public async Task<IReadOnlyList<DirectoryOrgUnit>> GetOrgUnitsAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            using var response = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, $"{Tenant(tenantId)}/org-units"), cancellationToken);
            var centers = await ReadAsync<List<OrgUnitResponse>>(response, cancellationToken);
            return centers.Where(c => c.Id != Guid.Empty && !string.IsNullOrEmpty(c.Code))
                .Select(c => new DirectoryOrgUnit(c.Id, c.Code ?? string.Empty, c.Name ?? c.Code ?? string.Empty, c.Active, c.ParentId, c.TypeName ?? string.Empty, c.CanOwnData))
                .ToList();
        }

        public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default)
        {
            if (roleCodes.Count == 0) return Task.FromResult<IReadOnlyList<DirectoryUser>>(Array.Empty<DirectoryUser>());
            return GetUsersAsync($"{Tenant(tenantId)}/users?roles={Uri.EscapeDataString(string.Join(",", roleCodes.Distinct()))}", cancellationToken);
        }

        public Task<IReadOnlyList<DirectoryUser>> GetByRolesInUnitAsync(string tenantId, IReadOnlyCollection<string> roleCodes, Guid orgUnitId,
            CancellationToken cancellationToken = default)
        {
            if (roleCodes.Count == 0) return Task.FromResult<IReadOnlyList<DirectoryUser>>(Array.Empty<DirectoryUser>());
            return GetUsersAsync($"{Tenant(tenantId)}/users?roles={Uri.EscapeDataString(string.Join(",", roleCodes.Distinct()))}&orgUnitId={orgUnitId:D}", cancellationToken);
        }

        private async Task<IReadOnlyList<DirectoryUser>> GetUsersAsync(string path, CancellationToken cancellationToken)
        {
            using var response = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);
            return ToUsers(await ReadAsync<List<UserResponse>>(response, cancellationToken));
        }

        private static string Tenant(string tenantId)
        {
            if (string.IsNullOrWhiteSpace(tenantId)) throw new ArgumentException("A tenant is required to read the user directory.");
            return $"internal/directory/tenants/{Uri.EscapeDataString(tenantId)}";
        }

        /// <summary>Sends with the directory token; a 401 (e.g. the auth service rotated its key) retries once with a new token.</summary>
        private async Task<HttpResponseMessage> SendAsync(Func<HttpRequestMessage> build, CancellationToken cancellationToken)
        {
            try
            {
                var client = _httpClients.CreateClient(AuthServiceContextSource.HttpClientName);
                client.BaseAddress ??= new Uri(_options.CurrentValue.ServiceBaseUrl!.TrimEnd('/') + "/");
                for (var attempt = 0; ; attempt++)
                {
                    var token = await _tokens.GetAsync(ServiceTokenProvider.DirectoryScopes, forceNew: attempt > 0, cancellationToken);
                    using var request = build();
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    var response = await client.SendAsync(request, cancellationToken);
                    if (response.StatusCode != HttpStatusCode.Unauthorized || attempt > 0) return response;
                    response.Dispose();
                }
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException
                                      && !cancellationToken.IsCancellationRequested)
            {
                throw new UserDirectoryUnavailableException("The auth service's user directory is unreachable.", e);
            }
        }

        private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (!response.IsSuccessStatusCode)
                throw new UserDirectoryUnavailableException($"The auth service's user directory answered {(int)response.StatusCode}.");
            try
            {
                return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                       ?? throw new UserDirectoryUnavailableException("The auth service's user directory sent an empty answer.");
            }
            catch (System.Text.Json.JsonException e)
            {
                throw new UserDirectoryUnavailableException("The auth service's user directory sent an unreadable answer.", e);
            }
        }

        private static IReadOnlyList<DirectoryUser> ToUsers(IEnumerable<UserResponse> users) =>
            users.Where(u => u.Id != Guid.Empty).Select(ToUser).ToList();

        private static DirectoryUser ToUser(UserResponse row)
        {
            var username = row.Username ?? string.Empty;
            var name = $"{row.FirstName} {row.LastName}".Trim();
            return new DirectoryUser(row.Id, username, row.Email ?? string.Empty, name.Length > 0 ? name : username);
        }
    }
}
