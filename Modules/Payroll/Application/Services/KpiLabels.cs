using Domain.Enums;

namespace Modules.Payroll.Application.Services
{
    /// <summary>How a KPI grade is written in messages to people.</summary>
    public static class KpiLabels
    {
        public static string Of(KiEnums kpi) => kpi switch
        {
            KiEnums.APlus => "A+",
            KiEnums.A => "A",
            KiEnums.BPlus => "B+",
            KiEnums.B => "B",
            KiEnums.C => "C",
            KiEnums.D => "D",
            _ => kpi.ToString(),
        };
    }
}
