namespace Modules.Payroll.Contracts
{
    /// <summary>
    /// What the KPI screen needs to know about a month beyond the KPIs: who taught each class (substitutes included,
    /// so a teacher's filter also finds the classes they stood in for), and which classes' KPI can no longer change:
    /// all of them once the month is locked in Chốt công, else those of a teacher whose month is closed (finalized by
    /// the manager, or pay approved).
    /// </summary>
    public class KpiMonthInfoDTO
    {
        public int Year { get; set; }
        public int Month { get; set; }
        /// <summary>The whole month is locked in Chốt công.</summary>
        public bool MonthLocked { get; set; }
        /// <summary>Teachers whose month is closed: a class of theirs (as its own teacher) is locked too.</summary>
        public List<Guid> ClosedTeacherIds { get; set; } = new();
        /// <summary>Classes with a session that month taught by a closed teacher (substitutes included).</summary>
        public List<Guid> LockedClassroomIds { get; set; } = new();
        /// <summary>Class → the teachers who taught (or are to teach) one of its sessions that month.</summary>
        public Dictionary<Guid, List<Guid>> TeachersByClassroom { get; set; } = new();
    }
}
