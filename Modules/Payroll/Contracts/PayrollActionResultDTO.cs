

namespace Modules.Payroll.Contracts
{
    /// <summary>Outcome of acting on several teachers at once: how many were done, and why the others were not.</summary>
    public sealed record PayrollActionResultDTO(int Done, IReadOnlyList<PayrollSkippedDTO> Skipped);
}
