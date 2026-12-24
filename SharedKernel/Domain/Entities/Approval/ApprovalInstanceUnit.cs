using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>A unit involved in a request, captured at submit (or set by hand), and how it was found.</summary>
    public class ApprovalInstanceUnit : BaseEntity
    {
        public Guid InstanceId { get; set; }

        public Guid OrgUnitId { get; set; }

        public ApprovalUnitSource Source { get; set; } = ApprovalUnitSource.Sessions;

        public Guid? SetByUserId { get; set; }

        public string? Reason { get; set; }
    }
}
