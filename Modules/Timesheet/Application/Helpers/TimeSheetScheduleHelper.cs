using Domain.Entities.TimeSheet;
using Domain.Repositories;
using Modules.Classroom.Contracts;

namespace Modules.Timesheet.Application.Helpers
{
    public static class TimeSheetScheduleHelper
    {
        /// <summary>
        /// Returns the Monday (start of week) for the given date.
        /// </summary>
        public static DateTime GetWeekStart(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.Date.AddDays(-diff);
        }

        /// <summary>
        /// Returns the scheduled teacher only when they differ from the class's own teacher
        /// (a substitute); null means "the class's teacher taught", which is stored as no override.
        /// </summary>
        public static async Task<Guid?> ResolveSubstituteTeacherAsync(IClassroomQueries classrooms, Guid classroomId, Guid? scheduleTeacherId)
        {
            if (!scheduleTeacherId.HasValue || scheduleTeacherId.Value == Guid.Empty) return null;
            var classroom = await classrooms.FindAsync(classroomId);
            return classroom?.TeacherId == scheduleTeacherId ? null : scheduleTeacherId;
        }

        /// <summary>
        /// Auto-creates a TimeSheet, ClassRoomTimeSheet, and TimesheetReviews
        /// based on the latest ClassRoomTimeSheet for the given classroom.
        /// </summary>
        public static async Task CreateAutoTimeSheetAsync(IUnitOfWork unitOfWork, IClassroomQueries classrooms, Guid classroomId, DateTime scheduledDate, Guid? scheduleTeacherId = null)
        {
            var classRoomTimeSheets = await unitOfWork.ClassRoomTimeSheets
                .GetListByConditionAsync(x => x.ClassRoomId == classroomId);

            var lastClassRoomTimeSheet = classRoomTimeSheets
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefault();

            if (lastClassRoomTimeSheet != null && lastClassRoomTimeSheet.TimeSheetId.HasValue)
            {
                var lastTimeSheet = await unitOfWork.TimeSheets.GetByIdAsync(lastClassRoomTimeSheet.TimeSheetId.Value);
                if (lastTimeSheet != null)
                {
                    var previousReviews = await unitOfWork.TimesheetReviews
                        .GetListByConditionAsync(x => x.TimesheetId == lastTimeSheet.Id);

                    var newTimeSheet = new TimeSheet
                    {
                        Id = Guid.NewGuid(),
                        Name = TimeHelper.GenerateTimesheetName(scheduledDate),
                        Date = scheduledDate.Date,
                        Description = lastTimeSheet.Description ?? string.Empty,
                        CreatedDate = DateTime.UtcNow
                    };

                    var newClassRoomTimeSheet = new ClassRoomTimeSheet
                    {
                        Id = Guid.NewGuid(),
                        TimeSheetId = newTimeSheet.Id,
                        ClassRoomId = classroomId,
                        NumberOfStudent = lastClassRoomTimeSheet.NumberOfStudent,
                        TeacherId = await ResolveSubstituteTeacherAsync(classrooms, classroomId, scheduleTeacherId),
                        CreatedDate = DateTime.UtcNow
                    };

                    var newReviews = previousReviews.Select(r => new TimesheetReview
                    {
                        Id = Guid.NewGuid(),
                        StudentId = r.StudentId,
                        TimesheetId = newTimeSheet.Id,
                        Review = string.Empty,
                        Progress = 0,
                        CreatedDate = DateTime.UtcNow
                    }).ToList();

                    await unitOfWork.TimeSheets.AddAsync(newTimeSheet);
                    await unitOfWork.ClassRoomTimeSheets.AddAsync(newClassRoomTimeSheet);
                    await unitOfWork.TimesheetReviews.AddRangeAsync(newReviews);
                }
            }
        }
    }
}
