using Domain.Enums;

namespace Modules.Classroom.Contracts
{
    /// <summary>A class as other modules see it.</summary>
    /// <param name="IsDeleted">Removed from the class list (soft-deleted); still known so history keeps its name.</param>
    /// <param name="Allowance">Paid per session on top of the salary rate.</param>
    /// <param name="TeacherId">The class's own teacher.</param>
    /// <param name="NumberOfStudent">The class size (the most students a session can have).</param>
    /// <param name="OrgUnitId">The unit the class belongs to (HR extension); null while not assigned.</param>
    /// <param name="CreatedDate">When the class was created (UTC).</param>
    public sealed record ClassroomSummary(
        Guid Id, string ClassCode, string ClassName, ClassRoomStatusEnums Status, bool IsDeleted,
        string Location, LevelEnums Level, decimal Allowance, Guid? TeacherId, int NumberOfStudent,
        Guid? OrgUnitId = null, DateTime CreatedDate = default);
}
