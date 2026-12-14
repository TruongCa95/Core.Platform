using System.Security.Claims;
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
                    var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? user.FindFirst("sub")?.Value;

                    if (Guid.TryParse(userIdClaim, out var userId))
                    {
                        userContextQuery.CurrentUserId = userId;
                    }

                    userContextQuery.Roles = user.FindAll(ClaimTypes.Role)
                        .Concat(user.FindAll("role"))
                        .Select(c => c.Value)
                        .Distinct()
                        .ToList();

                    userContextQuery.Permissions = user.FindAll("permissions")
                        .Select(c => c.Value)
                        .Distinct()
                        .ToList();
                }
            }

            return await next();
        }
    }
}
