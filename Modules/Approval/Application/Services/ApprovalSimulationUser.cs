namespace Modules.Approval.Application.Services
{
    public sealed class ApprovalSimulationUser
    {
        public Guid UserId { get; set; }

        public string? DisplayName { get; set; }

        /// <summary>For an excluded user, the reason code.</summary>
        public string? Reason { get; set; }
    }
}
