using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Identity
{
    /// <summary>
    /// The caller of the current request. <see cref="UserId"/> is the identity; <see cref="Username"/> is for display
    /// and audit text only and must never be used to look a user up or to decide access.
    /// </summary>
    public sealed record CurrentUser(Guid? UserId, string Username, string TenantId, string Email);

    public interface ICurrentUserService
    {
        Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Builds the caller from the validated access token (Phase 1): <c>sub</c> is the user id (the JwtBearer setup
    /// rejects any other subject), <c>preferred_username</c> the display name, <c>tenant_id</c> the tenant. Claim
    /// names are not remapped (<c>MapInboundClaims = false</c>).
    /// </summary>
    public sealed class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _http;
        private CurrentUser? _cached;

        public CurrentUserService(IHttpContextAccessor http)
        {
            _http = http;
        }

        public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default)
        {
            if (_cached != null) return Task.FromResult(_cached);

            var principal = _http.HttpContext?.User;
            var authenticated = principal?.Identity?.IsAuthenticated == true;
            Guid? userId = authenticated && Guid.TryParse(principal!.FindFirst("sub")?.Value, out var parsed) ? parsed : null;
            var username = authenticated ? principal!.FindFirst("preferred_username")?.Value ?? string.Empty : string.Empty;
            var tenantId = authenticated ? principal!.FindFirst("tenant_id")?.Value ?? string.Empty : string.Empty;
            var email = authenticated ? principal!.FindFirst("email")?.Value ?? string.Empty : string.Empty;
            _cached = new CurrentUser(userId, username, tenantId, email);
            return Task.FromResult(_cached);
        }
    }
}
