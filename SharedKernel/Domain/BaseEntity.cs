namespace Domain.Entities
{
    public class BaseEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The tenant (đơn vị) that owns the row. Never set by callers: the DbContext stamps it from the signed-in
        /// user's tenant on insert, filters every query by it, and refuses to save a row of another tenant.
        /// </summary>
        public string TenantId { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public string CreatedBy { get; set; } = string.Empty;

        public string UpdatedBy { get; set;} = string.Empty;

        public DateTime CreatedDate { get; set;} = DateTime.UtcNow;

        public DateTime UpdatedDate { get; set;} = DateTime.UtcNow;
    }
}
