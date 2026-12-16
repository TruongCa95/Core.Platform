using MediatR;

namespace BuildingBlocks.Models
{
    public abstract class UserContextQuery<TResult> : IRequest<TResult>, IUserContextQuery
    {
        public Guid? CurrentUserId { get; set; }
        /// <summary>
        /// Every row of the tenant, until data scopes (Phase 5) decide per resource from the permission matrix. Never
        /// decided from a role name.
        /// </summary>
        public virtual bool IsFullAccess => true;
    }
}
