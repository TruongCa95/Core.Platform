namespace Domain.Enums
{
    /// <summary>How the approvers of a level are found.</summary>
    public enum ApprovalAssignmentMode
    {
        /// <summary>The listed users (an ordered list), when they are eligible.</summary>
        SpecificUser = 1,

        /// <summary>The holders of the listed tenant roles in the scope unit (or an ancestor), when they are eligible.</summary>
        ScopedRole = 2,

        /// <summary>A registered server-side resolver, by code.</summary>
        OrganizationalResolver = 3
    }
}
