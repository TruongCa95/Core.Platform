namespace Modules.Payroll.Contracts
{
    /// <summary>Who taught (or is to teach) a session of a class: the substitute when one was recorded, else the class's teacher.</summary>
    public sealed record SessionTeacher(Guid ClassroomId, Guid TeacherId);
}
