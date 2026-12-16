using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Behaviors
{
    public class UserContextPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserContextPipelineBehavior(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (request is IUserContextQuery userContextQuery)
            {
                var user = _httpContextAccessor.HttpContext?.User;
                if (user?.Identity?.IsAuthenticated == true)
                {
                    // Claim names are not remapped (MapInboundClaims = false): sub is the user id.
                    var userIdClaim = user.FindFirst("sub")?.Value;

                    if (Guid.TryParse(userIdClaim, out var userId))
                    {
                        userContextQuery.CurrentUserId = userId;
                    }
                }
            }

            return await next();
        }
    }
}
