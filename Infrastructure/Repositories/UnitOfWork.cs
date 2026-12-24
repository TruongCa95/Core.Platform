using BuildingBlocks.Persistence;
using Domain.Entities.Organization;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Entities.Approval;
using Domain.Entities.Audit;
using Domain.Entities.WorkSchedule;
using Domain.Repositories;
using Infrastructure.Database;

namespace Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly MySqlDBContext _context;
        private IRepository<TimeSheet> _timeSheetRepository;
        private IRepository<ClassRoom> _classroomRepository;
        private IRepository<ClassRoomTimeSheet> _classroomTimesheetRepository;
        private IRepository<Students> _studentRepository;
        private IRepository<Salary> _salaryRepository;
        private IRepository<TimesheetReview> _timesheetReviewRepository;
        private IRepository<StudentClasses> _studentClassesRepository;
        private IRepository<TeacherClassMonthlyKPI> _teacherClassMonthlyKpiRepository;
        private IRepository<KPICriteria> _kpiCriteriaRepository;
        private IRepository<KPIScale> _kpiScaleRepository;
        private IRepository<TimeSheetSchedule> _timeSheetScheduleRepository;
        private IRepository<TimesheetPeriod>? _timesheetPeriodRepository;
        private IRepository<TimesheetSubmission>? _timesheetSubmissionRepository;
        private IRepository<AppNotification>? _notificationRepository;
        private IRepository<Announcement>? _announcementRepository;
        private IRepository<TaxContractType>? _taxContractTypeRepository;
        private IRepository<TaxRule>? _taxRuleRepository;
        private IRepository<TeacherTaxProfile>? _teacherTaxProfileRepository;
        private IRepository<PayrollPayment>? _payrollPaymentRepository;
        private IRepository<RevenueEntry>? _revenueEntryRepository;
        private IRepository<KpiChangeRequest>? _kpiChangeRequestRepository;
        private IRepository<PayrollAdjustment>? _payrollAdjustmentRepository;
        private IRepository<Position>? _positionRepository;
        private IRepository<Employee>? _employeeRepository;
        private IRepository<EmployeeAssignment>? _employeeAssignmentRepository;
        private IRepository<WorkShift>? _workShiftRepository;
        private IRepository<WorkScheduleRule>? _workScheduleRuleRepository;
        private IRepository<WorkScheduleEntry>? _workScheduleEntryRepository;
        private IRepository<AuditEntry>? _auditEntryRepository;
        private IRepository<WorkConflictReview>? _workConflictReviewRepository;
        private IRepository<ApprovalProcessSetting>? _approvalProcessSettings;
        private IRepository<ApprovalDefinition>? _approvalDefinitions;
        private IRepository<ApprovalDefinitionVersion>? _approvalDefinitionVersions;
        private IRepository<ApprovalLevel>? _approvalLevels;
        private IRepository<ApprovalInstance>? _approvalInstances;
        private IRepository<ApprovalInstanceUnit>? _approvalInstanceUnits;
        private IRepository<ApprovalTask>? _approvalTasks;
        private IRepository<ApprovalTaskCandidate>? _approvalTaskCandidates;
        private IRepository<ApprovalAction>? _approvalActions;
        private IRepository<ApprovalShadowRun>? _approvalShadowRuns;
        private readonly IReadOnlyList<ICommitCheck> _commitChecks;
        private readonly List<Func<Task>> _afterCommit = new();

        public UnitOfWork(MySqlDBContext context, 
            IRepository<TimeSheet> timeSheetRepository,
            IRepository<ClassRoom> classroomRepository,
            IRepository<ClassRoomTimeSheet> classroomTimesheetRepository,
            IRepository<Students> studentRepository,
            IRepository<Salary> salaryRepository,
            IRepository<TimesheetReview> timesheetReviewRepository,
            IRepository<StudentClasses> studentClassesRepository,
            IRepository<TeacherClassMonthlyKPI>? teacherClassMonthlyKpiRepository = null,
            IRepository<KPICriteria>? kpiCriteriaRepository = null,
            IRepository<KPIScale>? kpiScaleRepository = null,
            IEnumerable<ICommitCheck>? commitChecks = null)
        {
            _context = context;
            _commitChecks = commitChecks?.ToList() ?? new List<ICommitCheck>();
            _timeSheetRepository = timeSheetRepository;
            _classroomRepository = classroomRepository;
            _studentRepository = studentRepository;
            _salaryRepository = salaryRepository;
            _classroomTimesheetRepository = classroomTimesheetRepository;
            _timesheetReviewRepository = timesheetReviewRepository;
            _studentClassesRepository = studentClassesRepository;
            _teacherClassMonthlyKpiRepository = teacherClassMonthlyKpiRepository ?? new Repository<TeacherClassMonthlyKPI>(_context);
            _kpiCriteriaRepository = kpiCriteriaRepository ?? new Repository<KPICriteria>(_context);
            _kpiScaleRepository = kpiScaleRepository ?? new Repository<KPIScale>(_context);
            _timeSheetScheduleRepository = new Repository<TimeSheetSchedule>(_context);
        }

        public IRepository<TimeSheet> TimeSheets
        {
            get
            {
                return _timeSheetRepository ??= new Repository<TimeSheet>(_context);
            }
        }

        public IRepository<ClassRoom> Classrooms
        {
            get
            {
                return _classroomRepository ??= new Repository<ClassRoom>(_context);
            }
        }

        public IRepository<ClassRoomTimeSheet> ClassRoomTimeSheets
        {
            get
            {
                return _classroomTimesheetRepository ??= new Repository<ClassRoomTimeSheet>(_context);
            }
        }

        public IRepository<Students> Students
        {
            get
            {
                return _studentRepository ??= new Repository<Students>(_context);
            }
        }

        public IRepository<Salary> Salaries
        {
            get
            {
                return _salaryRepository ??= new Repository<Salary>(_context);
            }
        }

        public IRepository<TimesheetReview> TimesheetReviews
        {
            get
            {
                return _timesheetReviewRepository ??= new Repository<TimesheetReview>(_context);
            }
        }

        public IRepository<StudentClasses> StudentClasses
        {
            get
            {
                return _studentClassesRepository ??= new Repository<StudentClasses>(_context);
            }
        }

        public IRepository<TeacherClassMonthlyKPI> TeacherClassMonthlyKPIs
        {
            get
            {
                return _teacherClassMonthlyKpiRepository ??= new Repository<TeacherClassMonthlyKPI>(_context);
            }
        }

        public IRepository<KPICriteria> KPICriterias
        {
            get
            {
                return _kpiCriteriaRepository ??= new Repository<KPICriteria>(_context);
            }
        }

        public IRepository<KPIScale> KPIScales
        {
            get
            {
                return _kpiScaleRepository ??= new Repository<KPIScale>(_context);
            }
        }

        public IRepository<TimeSheetSchedule> TimeSheetSchedules
        {
            get
            {
                return _timeSheetScheduleRepository ??= new Repository<TimeSheetSchedule>(_context);
            }
        }

        public IRepository<TimesheetPeriod> TimesheetPeriods => _timesheetPeriodRepository ??= new Repository<TimesheetPeriod>(_context);

        public IRepository<TimesheetSubmission> TimesheetSubmissions => _timesheetSubmissionRepository ??= new Repository<TimesheetSubmission>(_context);

        public IRepository<AppNotification> Notifications => _notificationRepository ??= new Repository<AppNotification>(_context);

        public IRepository<TaxContractType> TaxContractTypes => _taxContractTypeRepository ??= new Repository<TaxContractType>(_context);

        public IRepository<TaxRule> TaxRules => _taxRuleRepository ??= new Repository<TaxRule>(_context);

        public IRepository<TeacherTaxProfile> TeacherTaxProfiles => _teacherTaxProfileRepository ??= new Repository<TeacherTaxProfile>(_context);
        public IRepository<PayrollPayment> PayrollPayments => _payrollPaymentRepository ??= new Repository<PayrollPayment>(_context);
        public IRepository<RevenueEntry> RevenueEntries => _revenueEntryRepository ??= new Repository<RevenueEntry>(_context);
        public IRepository<KpiChangeRequest> KpiChangeRequests => _kpiChangeRequestRepository ??= new Repository<KpiChangeRequest>(_context);
        public IRepository<PayrollAdjustment> PayrollAdjustments => _payrollAdjustmentRepository ??= new Repository<PayrollAdjustment>(_context);

        public IRepository<Position> Positions => _positionRepository ??= new Repository<Position>(_context);

        public IRepository<Employee> Employees => _employeeRepository ??= new Repository<Employee>(_context);

        public IRepository<EmployeeAssignment> EmployeeAssignments => _employeeAssignmentRepository ??= new Repository<EmployeeAssignment>(_context);

        public IRepository<WorkShift> WorkShifts => _workShiftRepository ??= new Repository<WorkShift>(_context);

        public IRepository<WorkScheduleRule> WorkScheduleRules => _workScheduleRuleRepository ??= new Repository<WorkScheduleRule>(_context);

        public IRepository<WorkScheduleEntry> WorkScheduleEntries => _workScheduleEntryRepository ??= new Repository<WorkScheduleEntry>(_context);

        public IRepository<AuditEntry> AuditEntries => _auditEntryRepository ??= new Repository<AuditEntry>(_context);

        public IRepository<WorkConflictReview> WorkConflictReviews => _workConflictReviewRepository ??= new Repository<WorkConflictReview>(_context);

        public IRepository<ApprovalProcessSetting> ApprovalProcessSettings => _approvalProcessSettings ??= new Repository<ApprovalProcessSetting>(_context);

        public IRepository<ApprovalDefinition> ApprovalDefinitions => _approvalDefinitions ??= new Repository<ApprovalDefinition>(_context);

        public IRepository<ApprovalDefinitionVersion> ApprovalDefinitionVersions => _approvalDefinitionVersions ??= new Repository<ApprovalDefinitionVersion>(_context);

        public IRepository<ApprovalLevel> ApprovalLevels => _approvalLevels ??= new Repository<ApprovalLevel>(_context);

        public IRepository<ApprovalInstance> ApprovalInstances => _approvalInstances ??= new Repository<ApprovalInstance>(_context);

        public IRepository<ApprovalInstanceUnit> ApprovalInstanceUnits => _approvalInstanceUnits ??= new Repository<ApprovalInstanceUnit>(_context);

        public IRepository<ApprovalTask> ApprovalTasks => _approvalTasks ??= new Repository<ApprovalTask>(_context);

        public IRepository<ApprovalTaskCandidate> ApprovalTaskCandidates => _approvalTaskCandidates ??= new Repository<ApprovalTaskCandidate>(_context);

        public IRepository<ApprovalAction> ApprovalActions => _approvalActions ??= new Repository<ApprovalAction>(_context);

        public IRepository<ApprovalShadowRun> ApprovalShadowRuns => _approvalShadowRuns ??= new Repository<ApprovalShadowRun>(_context);

        public IRepository<Announcement> Announcements => _announcementRepository ??= new Repository<Announcement>(_context);

        public async Task<int> CompleteAsync()
        {
            if (_context.ChangeTracker.HasChanges())
            {
                // A refusal here throws before anything is written.
                foreach (var check in _commitChecks) await check.EnsureCanCommitAsync();
            }

            // One SaveChanges: EF runs it in one database transaction, so the request's changes are kept or lost together.
            var saved = await _context.SaveChangesAsync();

            var actions = _afterCommit.ToList();
            _afterCommit.Clear();
            foreach (var action in actions) await action();
            return saved;
        }

        public void AfterCommit(Func<Task> action) => _afterCommit.Add(action);

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
