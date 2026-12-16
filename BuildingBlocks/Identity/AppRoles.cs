namespace BuildingBlocks.Identity
{
    /// <summary>Role codes with a fixed meaning. Only ADMIN has one: each tenant's system role, which holds every permission.</summary>
    public static class AppRoles
    {
        public const string Admin = "ADMIN";
    }
}
