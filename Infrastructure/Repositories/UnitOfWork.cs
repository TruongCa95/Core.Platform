using Domain.Entities.TimeSheet;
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
            IRepository<KPIScale>? kpiScaleRepository = null)
        {
            _context = context;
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

        public IRepository<Announcement> Announcements => _announcementRepository ??= new Repository<Announcement>(_context);

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
