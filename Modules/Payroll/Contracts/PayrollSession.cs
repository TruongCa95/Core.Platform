using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>One taught session as payroll needs it: when, which class, how many students, and who taught.</summary>
    /// <param name="Allowance">The class's allowance per session.</param>
    /// <param name="TeacherId">The substitute when one was recorded, else the class's own teacher; null when neither is known.</param>
    public sealed record PayrollSession(
        DateTime Date, Guid ClassroomId, string ClassCode, decimal Allowance, int Students, LevelEnums Level, Guid? TeacherId);
}
