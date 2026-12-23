using BuildingBlocks.Authorization.Catalog;

namespace Modules.Payroll.Authorization;

/// <summary>Permissions of the Payroll module: salary rates, KPI, tax, payroll payments and revenue (groups of one module).</summary>
public sealed class PayrollAuthorizationCatalog : ModuleCatalog
{
    public const string ModuleCode = "PAYROLL";
    public const string ModuleName = "Payroll (salaries, KPI, tax, payments and revenue)";

    [Permission("Open the Payroll module.", IsUnitScopable = true)]
    public const string Access = ModuleCode + Separator + AccessAction;

    [Permission("View teachers' monthly KPI.", IsUnitScopable = true)]
    public const string KpiView = ModuleCode + Separator + "KPI_VIEW";

    [Permission("Request a change of a class's monthly KPI, with a reason; it takes effect once approved.", IsHighRisk = true, IsUnitScopable = true)]
    public const string KpiManage = ModuleCode + Separator + "KPI_MANAGE";

    [Permission("Approve or reject requested changes of a class's monthly KPI (not one's own).", IsHighRisk = true, IsUnitScopable = true)]
    public const string KpiApprove = ModuleCode + Separator + "KPI_APPROVE";

    [Permission("View KPI criteria and scales.")]
    public const string KpiConfigView = ModuleCode + Separator + "KPI_CONFIG_VIEW";

    [Permission("Edit or delete KPI criteria and scales.", IsHighRisk = true)]
    public const string KpiConfigManage = ModuleCode + Separator + "KPI_CONFIG_MANAGE";

    [Permission("View salary rates.")]
    public const string SalaryRateView = ModuleCode + Separator + "SALARY_RATE_VIEW";

    [Permission("Create, edit or delete salary rates.", IsHighRisk = true)]
    public const string SalaryRateManage = ModuleCode + Separator + "SALARY_RATE_MANAGE";

    [Permission("View tax contract types, their rules and teachers' tax profiles.")]
    public const string TaxView = ModuleCode + Separator + "TAX_VIEW";

    [Permission("Create, edit or delete tax contract types and their rules.", IsHighRisk = true)]
    public const string TaxManage = ModuleCode + Separator + "TAX_MANAGE";

    [Permission("Assign a teacher's contract type and dependants.", IsHighRisk = true)]
    public const string TaxProfileManage = ModuleCode + Separator + "TAX_PROFILE_MANAGE";

    [Permission("View the monthly payroll report of every teacher and its payment status.")]
    public const string PaymentView = ModuleCode + Separator + "PAYMENT_VIEW";

    [Permission("Approve a finalized teacher month for payment (freezing its amounts), or withdraw an approval not yet paid.", IsHighRisk = true)]
    public const string PaymentApprove = ModuleCode + Separator + "PAYMENT_APPROVE";

    [Permission("Mark approved pay as paid out, or undo that mark.", IsHighRisk = true)]
    public const string PaymentMarkPaid = ModuleCode + Separator + "PAYMENT_MARK_PAID";

    [Permission("View the revenue report: revenue entered by month and class against payroll cost.")]
    public const string RevenueView = ModuleCode + Separator + "REVENUE_VIEW";

    [Permission("Enter, edit or delete revenue figures.", IsHighRisk = true)]
    public const string RevenueManage = ModuleCode + Separator + "REVENUE_MANAGE";

    public PayrollAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
}
