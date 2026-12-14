namespace Domain.Enums
{
    /// <summary>Who an announcement is addressed to.</summary>
    public enum AnnouncementAudience
    {
        /// <summary>Every enabled user of the tenant.</summary>
        All = 0,

        /// <summary>Users holding at least one of the chosen roles (a "bộ phận").</summary>
        Roles = 1,

        /// <summary>A hand-picked list of users.</summary>
        Users = 2
    }
}
