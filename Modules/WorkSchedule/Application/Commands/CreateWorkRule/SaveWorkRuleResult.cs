namespace Modules.WorkSchedule.Application.Commands.CreateWorkRule
{
    /// <summary>A saved rule. <paramref name="Warning"/> is set when it is legal but makes no session (no chosen weekday falls in its dates).</summary>
    public sealed record SaveWorkRuleResult(Guid Id, int Version, bool HasSessions, string? Warning);
}
