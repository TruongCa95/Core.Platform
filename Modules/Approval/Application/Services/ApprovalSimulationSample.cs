namespace Modules.Approval.Application.Services
{
    /// <summary>A made-up request to run through a definition: who it is about, who submits it and which units it touches.</summary>
    public sealed class ApprovalSimulationSample
    {
        public Guid? SubjectUserId { get; set; }

        /// <summary>Defaults to the subject (a self-submit).</summary>
        public Guid? SubmitterUserId { get; set; }

        public List<Guid> OrgUnitIds { get; set; } = new();
    }
}
