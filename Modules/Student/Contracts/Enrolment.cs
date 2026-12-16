

namespace Modules.Student.Contracts
{
    /// <summary>A student's active place in a class.</summary>
    public sealed record Enrolment(Guid ClassId, Guid StudentId);
}
