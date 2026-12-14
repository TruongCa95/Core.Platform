using MediatR;

namespace BuildingBlocks.Models
{
    public abstract class UserContextQuery<TResult> : IRequest<TResult>, IUserContextQuery
    {
        public Guid? CurrentUserId { get; set; }
        public List<string> Roles { get; set; } = new();
        public List<string> Permissions { get; set; } = new();

        /// <summary>
        /// Roles with full system-wide access across all data (ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER)
        /// </summary>
        // TODO: Role check commented out for future implementation
        // Roles.Any(r => r.Equals("ADMIN", StringComparison.OrdinalIgnoreCase)
        //             || r.Equals("SYSTEM_ADMIN", StringComparison.OrdinalIgnoreCase)
        //             || r.Equals("DIRECTOR", StringComparison.OrdinalIgnoreCase)
        //             || r.Equals("MANAGER", StringComparison.OrdinalIgnoreCase));
        public virtual bool IsFullAccess => true;
    }
}
