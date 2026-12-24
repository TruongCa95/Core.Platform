namespace Modules.Approval.Application.Services
{
    /// <summary>What creating, saving or copying a draft returns: the ids and the token the next save must send.</summary>
    public sealed class ApprovalDraftResult
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }

        public int VersionNo { get; set; }

        /// <summary>The version's concurrency token (<c>expectedVersion</c> of the next save or publish).</summary>
        public int VersionToken { get; set; }
    }
}
