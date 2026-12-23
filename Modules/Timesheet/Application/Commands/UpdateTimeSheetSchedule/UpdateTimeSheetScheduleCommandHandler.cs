using BuildingBlocks.Helpers;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Application.Services;
using System.Linq;
using Modules.Timesheet.Application.Helpers;

namespace Modules.Timesheet.Application.Commands.UpdateTimeSheetSchedule
{
    public class UpdateTimeSheetScheduleCommandHandler : IRequestHandler<UpdateTimeSheetScheduleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IClassUnitScope _unitScope;

        public UpdateTimeSheetScheduleCommandHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms, IClassUnitScope unitScope)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _unitScope = unitScope;
        }

        public async Task<bool> Handle(UpdateTimeSheetScheduleCommand request, CancellationToken cancellationToken)
        {
            var schedule = await _unitOfWork.TimeSheetSchedules.GetByIdAsync(request.Id);
            if (schedule == null || !schedule.IsActive)
            {
                throw new KeyNotFoundException("Không tìm thấy lịch giảng dạy cần chỉnh sửa.");
            }
            // The schedule's class and the class it moves to must both be in the caller's unit scope.
            await _unitScope.EnsureInScopeAsync(request.Scope, new[] { schedule.ClassroomId, request.ClassroomId }, cancellationToken);

            // Quy tắc nghiệp vụ: Nếu thời gian đã qua ngày lên lịch (ngày trong quá khứ) thì không cho phép sửa.
            if (schedule.ScheduledDate.Date < VietnamTime.Today)
            {
                throw new ArgumentException("Không thể chỉnh sửa lịch giảng dạy của ngày đã qua.");
            }

            // Ngày lên lịch mới cũng không được phép chọn ngày trong quá khứ
            if (request.ScheduledDate.Date < VietnamTime.Today)
            {
                throw new ArgumentException("Ngày lên lịch mới không thể là ngày trong quá khứ.");
            }

            TimeSpan start = TimeSpan.TryParse(request.StartTime, out var parsedStart) ? parsedStart : new TimeSpan(18, 0, 0);
            TimeSpan end = TimeSpan.TryParse(request.EndTime, out var parsedEnd) ? parsedEnd : new TimeSpan(19, 30, 0);

            bool classChanged = schedule.ClassroomId != request.ClassroomId;
            bool dateChanged = schedule.ScheduledDate.Date != request.ScheduledDate.Date;

            if (classChanged || dateChanged)
            {
                var oldClassRoomTimeSheets = await _unitOfWork.ClassRoomTimeSheets
                    .GetListByConditionAsync(x => x.ClassRoomId == schedule.ClassroomId);
                
                var oldTimeSheetIds = oldClassRoomTimeSheets
                    .Where(x => x.TimeSheetId.HasValue)
                    .Select(x => x.TimeSheetId.Value)
                    .ToList();

                TimeSheet targetTimeSheet = null;
                if (oldTimeSheetIds.Any())
                {
                    var targetTimeSheets = await _unitOfWork.TimeSheets
                        .GetListByConditionAsync(x => x.Date.Date == schedule.ScheduledDate.Date);
                    targetTimeSheet = targetTimeSheets.FirstOrDefault(x => oldTimeSheetIds.Contains(x.Id));
                }

                if (classChanged)
                {
                    // Delete old timesheet
                    if (targetTimeSheet != null)
                    {
                        var relationships = await _unitOfWork.ClassRoomTimeSheets
                            .GetListByConditionAsync(x => x.TimeSheetId == targetTimeSheet.Id);
                        if (relationships.Any())
                        {
                            await _unitOfWork.ClassRoomTimeSheets.DeleteByIdsAsync(relationships.Select(x => x.Id));
                        }

                        var reviews = await _unitOfWork.TimesheetReviews
                            .GetListByConditionAsync(x => x.TimesheetId == targetTimeSheet.Id);
                        if (reviews.Any())
                        {
                            await _unitOfWork.TimesheetReviews.DeleteByIdsAsync(reviews.Select(x => x.Id));
                        }

                        await _unitOfWork.TimeSheets.DeleteAsync(targetTimeSheet.Id);
                    }

                    // Create new timesheet for new classroom
                    var classRoomTimeSheets = await _unitOfWork.ClassRoomTimeSheets
                        .GetListByConditionAsync(x => x.ClassRoomId == request.ClassroomId);
                    
                    var lastClassRoomTimeSheet = classRoomTimeSheets
                        .OrderByDescending(x => x.CreatedDate)
                        .FirstOrDefault();

                    if (lastClassRoomTimeSheet != null && lastClassRoomTimeSheet.TimeSheetId.HasValue)
                    {
                        var lastTimeSheet = await _unitOfWork.TimeSheets.GetByIdAsync(lastClassRoomTimeSheet.TimeSheetId.Value);
                        if (lastTimeSheet != null)
                        {
                            var previousReviews = await _unitOfWork.TimesheetReviews
                                .GetListByConditionAsync(x => x.TimesheetId == lastTimeSheet.Id);

                            var newTimeSheet = new TimeSheet
                            {
                                Id = Guid.NewGuid(),
                                Name = TimeHelper.GenerateTimesheetName(request.ScheduledDate),
                                Date = request.ScheduledDate.Date,
                                Description = lastTimeSheet.Description ?? string.Empty,
                                CreatedDate = DateTime.UtcNow
                            };

                            var newClassRoomTimeSheet = new ClassRoomTimeSheet
                            {
                                Id = Guid.NewGuid(),
                                TimeSheetId = newTimeSheet.Id,
                                ClassRoomId = request.ClassroomId,
                                NumberOfStudent = lastClassRoomTimeSheet.NumberOfStudent,
                                TeacherId = await TimeSheetScheduleHelper.ResolveSubstituteTeacherAsync(_classrooms, request.ClassroomId, request.TeacherId),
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

                            await _unitOfWork.TimeSheets.AddAsync(newTimeSheet);
                            await _unitOfWork.ClassRoomTimeSheets.AddAsync(newClassRoomTimeSheet);
                            await _unitOfWork.TimesheetReviews.AddRangeAsync(newReviews);
                        }
                    }
                }
                else if (dateChanged && targetTimeSheet != null)
                {
                    // Only date changed, update the timesheet date
                    targetTimeSheet.Date = request.ScheduledDate.Date;
                    targetTimeSheet.Name = TimeHelper.GenerateTimesheetName(request.ScheduledDate.Date);
                    targetTimeSheet.UpdatedDate = DateTime.UtcNow;
                    await _unitOfWork.TimeSheets.UpdateAsync(targetTimeSheet);
                }
            }

            // Same class, different teacher: the day's existing timesheet follows the new (substitute) teacher.
            if (!classChanged && schedule.TeacherId != request.TeacherId)
            {
                var sameDay = await _unitOfWork.TimeSheets
                    .GetListByConditionAsync(x => x.Date.Date == schedule.ScheduledDate.Date);
                var sameDayIds = sameDay.Select(x => x.Id).ToList();
                var links = await _unitOfWork.ClassRoomTimeSheets
                    .GetListByConditionAsync(x => x.ClassRoomId == schedule.ClassroomId);
                var substitute = await TimeSheetScheduleHelper.ResolveSubstituteTeacherAsync(_classrooms, request.ClassroomId, request.TeacherId);
                foreach (var link in links.Where(l => l.TimeSheetId.HasValue && sameDayIds.Contains(l.TimeSheetId.Value)))
                {
                    link.TeacherId = substitute;
                    await _unitOfWork.ClassRoomTimeSheets.UpdateAsync(link);
                }
            }

            schedule.ClassroomId = request.ClassroomId;
            schedule.TeacherId = request.TeacherId;
            schedule.ScheduledDate = request.ScheduledDate.Date;
            schedule.StartTime = start;
            schedule.EndTime = end;
            schedule.RoomName = request.RoomName;
            schedule.Note = request.Note;
            schedule.UpdatedDate = DateTime.UtcNow;

            await _unitOfWork.TimeSheetSchedules.UpdateAsync(schedule);
            await _unitOfWork.CompleteAsync();

            return true;
        }
    }
}
