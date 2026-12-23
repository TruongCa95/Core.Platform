namespace Domain.Entities.Organization
{
    /// <summary>
    /// A job position of the tenant (teacher, receptionist, ...). HR data only: a position never grants a permission;
    /// what a person may do comes from the roles assigned in the Auth service.
    /// </summary>
    public class Position : BaseEntity
    {
        /// <summary>Unique per tenant, upper case (TEACHER, RECEPTIONIST, ...).</summary>
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>The position teaches classes (teacher, teaching assistant): its holders can be scheduled to teach.</summary>
        public bool IsTeaching { get; set; }

        public int DisplayOrder { get; set; }
    }
}
