using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Identity
{
    /// <summary>The caller of the current request.</summary>
    public sealed record CurrentUser(Guid? UserId, string Username, string TenantId, IReadOnlyList<string> Roles, bool IsPrivileged, string Email);

    public interface ICurrentUserService
    {
        Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Builds the caller from the JWT claims. The token's subject is the username (not the user id), so the id
    /// the timesheet data uses (<c>TeacherId</c>) is looked up through <see cref="IUserDirectory"/>.
    /// </summary>
    public sealed class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _http;
        private readonly IUserDirectory _directory;
        private CurrentUser? _cached;

        public CurrentUserService(IHttpContextAccessor http, IUserDirectory directory)
        {
            _http = http;
            _directory = directory;
        }

        public async Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default)
        {
            if (_cached != null) return _cached;

            var principal = _http.HttpContext?.User;
            var username = principal?.FindFirst("sub")?.Value ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            var tenantId = principal?.FindFirst("tenant_id")?.Value ?? string.Empty;
            var email = principal?.FindFirst("email")?.Value ?? principal?.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;
            var roles = principal == null
                ? new List<string>()
                : principal.FindAll(ClaimTypes.Role).Concat(principal.FindAll("role")).Select(c => c.Value).Distinct().ToList();

            Guid? userId = Guid.TryParse(username, out var parsed) ? parsed : null;
            if (userId == null && username.Length > 0 && tenantId.Length > 0)
            {
                userId = (await _directory.FindByUsernameAsync(tenantId, username, cancellationToken))?.Id;
            }

            _cached = new CurrentUser(userId, username, tenantId, roles, AppRoles.IsPrivileged(roles), email);
            return _cached;
        }
    }
}
