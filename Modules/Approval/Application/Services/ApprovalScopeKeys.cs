namespace Modules.Approval.Application.Services
{
    /// <summary>The non-null key of "tenant default or one unit" used by the unique indexes of settings and definitions.</summary>
    public static class ApprovalScopeKeys
    {
        public const string Tenant = "TENANT";

        public static string For(Guid? orgUnitId) => orgUnitId is { } id ? id.ToString("D") : Tenant;
    }
}
