using Domain.Entities.TimeSheet;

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
        Task<int> CompleteAsync();
    }
}
