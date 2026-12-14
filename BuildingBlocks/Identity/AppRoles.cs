namespace BuildingBlocks.Identity
{
    /// <summary>Role codes the timesheet workflow cares about (the codes live in the auth service's roles table).</summary>
    public static class AppRoles
    {
        public const string Admin = "ADMIN";
        public const string SystemAdmin = "SYSTEM_ADMIN";
        public const string Director = "DIRECTOR";
        public const string Manager = "MANAGER";
        public const string Teacher = "TEACHER";
        public const string TeachingAssistant = "TEACHING_ASSISTANT";

        /// <summary>Roles that run the payroll side: they close months and are never locked out of editing.</summary>
        public static readonly string[] Privileged = { Admin, SystemAdmin, Director, Manager };

        /// <summary>Roles that teach, i.e. the people who are told a month is locked.</summary>
        public static readonly string[] Teaching = { Teacher, TeachingAssistant };

        public static bool IsPrivileged(IEnumerable<string> roles) =>
            roles.Any(r => Privileged.Contains(r, StringComparer.OrdinalIgnoreCase));
    }
}
