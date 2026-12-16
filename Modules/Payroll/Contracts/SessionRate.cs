using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>A salary rate: what one session of the level pays for that many students.</summary>
    public sealed record SessionRate(LevelEnums Level, int Students, decimal Money);
}
