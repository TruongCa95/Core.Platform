namespace Domain.Enums
{
    /// <summary>Which unit(s) a level's approvers must be eligible in.</summary>
    public enum ApprovalScopePolicy
    {
        /// <summary>Every involved unit of the request (the intersection of their eligible users).</summary>
        RequestUnit = 1,

        /// <summary>One configured unit.</summary>
        SpecificUnit = 2,

        /// <summary>Holders of the permission tenant-wide only.</summary>
        Tenant = 3
    }
}
