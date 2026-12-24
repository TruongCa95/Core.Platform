using Domain.Entities.Organization;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Entities.Approval;
using Domain.Entities.Audit;
using Domain.Entities.WorkSchedule;

namespace Domain.Repositories
{
    public interface IUnitOfWork : IDisposable
    {
        IRepository<TimeSheet> TimeSheets { get; }
        IRepository<ClassRoom> Classrooms { get; }
        IRepository<ClassRoomTimeSheet> ClassRoomTimeSheets { get; }
        IRepository<Students> Students { get; }
        IRepository<Salary> Salaries { get; }
        IRepository<TimesheetReview> TimesheetReviews { get; }
        IRepository<StudentClasses> StudentClasses { get; }
        IRepository<TeacherClassMonthlyKPI> TeacherClassMonthlyKPIs { get; }
        IRepository<KPICriteria> KPICriterias { get; }
        IRepository<KPIScale> KPIScales { get; }
        IRepository<TimeSheetSchedule> TimeSheetSchedules { get; }
        IRepository<TimesheetPeriod> TimesheetPeriods { get; }
        IRepository<TimesheetSubmission> TimesheetSubmissions { get; }
        IRepository<AppNotification> Notifications { get; }
        IRepository<Announcement> Announcements { get; }
        IRepository<TaxContractType> TaxContractTypes { get; }
        IRepository<TaxRule> TaxRules { get; }
        IRepository<TeacherTaxProfile> TeacherTaxProfiles { get; }
        IRepository<PayrollPayment> PayrollPayments { get; }
        IRepository<RevenueEntry> RevenueEntries { get; }
        IRepository<KpiChangeRequest> KpiChangeRequests { get; }
        IRepository<PayrollAdjustment> PayrollAdjustments { get; }
        IRepository<Position> Positions { get; }
        IRepository<Employee> Employees { get; }
        IRepository<EmployeeAssignment> EmployeeAssignments { get; }
        IRepository<WorkShift> WorkShifts { get; }
        IRepository<WorkScheduleRule> WorkScheduleRules { get; }
        IRepository<WorkScheduleEntry> WorkScheduleEntries { get; }
        IRepository<AuditEntry> AuditEntries { get; }
        IRepository<WorkConflictReview> WorkConflictReviews { get; }
        IRepository<ApprovalProcessSetting> ApprovalProcessSettings { get; }
        IRepository<ApprovalDefinition> ApprovalDefinitions { get; }
        IRepository<ApprovalDefinitionVersion> ApprovalDefinitionVersions { get; }
        IRepository<ApprovalLevel> ApprovalLevels { get; }
        IRepository<ApprovalInstance> ApprovalInstances { get; }
        IRepository<ApprovalInstanceUnit> ApprovalInstanceUnits { get; }
        IRepository<ApprovalTask> ApprovalTasks { get; }
        IRepository<ApprovalTaskCandidate> ApprovalTaskCandidates { get; }
        IRepository<ApprovalAction> ApprovalActions { get; }
        IRepository<ApprovalShadowRun> ApprovalShadowRuns { get; }
        /// <summary>
        /// Saves every change of the request in one SaveChanges (one database transaction): repositories only stage
        /// changes. Runs the commit checks first (e.g. the second check of a high-risk permission); if one refuses,
        /// nothing is saved. Then runs the actions registered with <see cref="AfterCommit"/>.
        /// </summary>
        Task<int> CompleteAsync();

        /// <summary>
        /// Runs <paramref name="action"/> once the next <see cref="CompleteAsync"/> has saved; dropped when nothing is
        /// saved. For side effects that must not happen for unsaved work, such as sending email.
        /// </summary>
        void AfterCommit(Func<Task> action);
    }
}
