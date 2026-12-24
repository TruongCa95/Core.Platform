namespace Domain.Entities.Approval
{
    /// <summary>A binding: (process, tenant default or one unit) to its currently published version.</summary>
    public class ApprovalDefinition : BaseEntity
    {
        public string ProcessType { get; set; } = string.Empty;

        /// <summary><c>TENANT</c> or the unit id.</summary>
        public string ScopeKey { get; set; } = string.Empty;

        public Guid? OrgUnitId { get; set; }

        public string Name { get; set; } = string.Empty;

        /// <summary>The published version (no foreign key: it would make the two tables point at each other).</summary>
        public Guid? PublishedVersionId { get; set; }

        public int Version { get; set; } = 1;
    }
}
