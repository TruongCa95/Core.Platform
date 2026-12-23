using BuildingBlocks.Helpers;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Helpers;

namespace Modules.Timesheet.Application.Commands.CloneWeekTimeSheetSchedule
{
    public class CloneWeekTimeSheetScheduleCommandHandler
        : IRequestHandler<CloneWeekTimeSheetScheduleCommand, CloneWeekTimeSheetScheduleResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IClassUnitScope _unitScope;

        public CloneWeekTimeSheetScheduleCommandHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms, IClassUnitScope unitScope)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _unitScope = unitScope;
        }

        public async Task<CloneWeekTimeSheetScheduleResult> Handle(
            CloneWeekTimeSheetScheduleCommand request,
            CancellationToken cancellationToken)
        {
            var sourceWeekStart = TimeSheetScheduleHelper.GetWeekStart(request.SourceWeekDate);
            var sourceWeekEnd = sourceWeekStart.AddDays(6);
            var targetWeekStart = TimeSheetScheduleHelper.GetWeekStart(request.TargetWeekDate);
            var targetWeekEnd = targetWeekStart.AddDays(6);

            if (sourceWeekStart == targetWeekStart)
            {
                throw new ArgumentException("Tuần nguồn và tuần đích không được trùng nhau.");
            }

            if (targetWeekEnd < VietnamTime.Today)
            {
                throw new ArgumentException("Không thể clone lịch sang tuần đã qua.");
            }

            var sourceSchedules = await _unitOfWork.TimeSheetSchedules.GetListByConditionAsync(s =>
                s.IsActive &&
                s.ScheduledDate >= sourceWeekStart &&
                s.ScheduledDate <= sourceWeekEnd);

            if (request.ClassroomId.HasValue && request.ClassroomId.Value != Guid.Empty)
            {
                sourceSchedules = sourceSchedules
                    .Where(s => s.ClassroomId == request.ClassroomId.Value)
                    .ToList();
            }

            if (request.TeacherId.HasValue && request.TeacherId.Value != Guid.Empty)
            {
                sourceSchedules = sourceSchedules
                    .Where(s => s.TeacherId == request.TeacherId.Value)
                    .ToList();
            }

            // Only the schedules of classes in the caller's unit scope are cloned (HR extension).
            var inScope = await _unitScope.InScopeAsync(request.Scope, sourceSchedules.Select(s => s.ClassroomId), cancellationToken);
            sourceSchedules = sourceSchedules.Where(s => inScope.Contains(s.ClassroomId)).ToList();

            if (request.DaysOfWeek != null && request.DaysOfWeek.Count > 0)
            {
                var allowedDays = request.DaysOfWeek.ToHashSet();
                sourceSchedules = sourceSchedules
                    .Where(s => allowedDays.Contains(s.ScheduledDate.DayOfWeek))
                    .ToList();
            }

            if (sourceSchedules.Count == 0)
            {
                return new CloneWeekTimeSheetScheduleResult
                {
                    SourceWeekStart = sourceWeekStart,
                    SourceWeekEnd = sourceWeekEnd,
                    TargetWeekStart = targetWeekStart,
                    TargetWeekEnd = targetWeekEnd,
                    ClonedCount = 0,
                    SkippedCount = 0,
                    Message = "Không có lịch học nào trong tuần nguồn phù hợp để clone."
                };
            }

            var existingTargetSchedules = request.SkipDuplicates
                ? await _unitOfWork.TimeSheetSchedules.GetListByConditionAsync(s =>
                    s.IsActive &&
                    s.ScheduledDate >= targetWeekStart &&
                    s.ScheduledDate <= targetWeekEnd)
                : new List<TimeSheetSchedule>();

            var createdIds = new List<Guid>();
            int skippedCount = 0;

            foreach (var src in sourceSchedules.OrderBy(s => s.ScheduledDate).ThenBy(s => s.StartTime))
            {
                int dayOffset = (src.ScheduledDate.Date - sourceWeekStart).Days;
                DateTime targetDate = targetWeekStart.AddDays(dayOffset);

                if (targetDate < VietnamTime.Today)
                {
                    skippedCount++;
                    continue;
                }

                if (request.SkipDuplicates && existingTargetSchedules.Any(t =>
                    t.ClassroomId == src.ClassroomId &&
                    t.ScheduledDate.Date == targetDate &&
                    t.StartTime == src.StartTime &&
                    t.EndTime == src.EndTime))
                {
                    skippedCount++;
                    continue;
                }

                var newSchedule = new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = src.ClassroomId,
                    TeacherId = src.TeacherId,
                    ScheduledDate = targetDate,
                    StartTime = src.StartTime,
                    EndTime = src.EndTime,
                    RoomName = src.RoomName,
                    Note = src.Note,
                    Status = 0,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                };

                await _unitOfWork.TimeSheetSchedules.AddAsync(newSchedule);
                await TimeSheetScheduleHelper.CreateAutoTimeSheetAsync(_unitOfWork, _classrooms, src.ClassroomId, targetDate, src.TeacherId);

                if (request.SkipDuplicates)
                {
                    existingTargetSchedules.Add(newSchedule);
                }

                createdIds.Add(newSchedule.Id);
            }

            if (createdIds.Count > 0)
            {
                await _unitOfWork.CompleteAsync();
            }

            return new CloneWeekTimeSheetScheduleResult
            {
                SourceWeekStart = sourceWeekStart,
                SourceWeekEnd = sourceWeekEnd,
                TargetWeekStart = targetWeekStart,
                TargetWeekEnd = targetWeekEnd,
                ClonedCount = createdIds.Count,
                SkippedCount = skippedCount,
                CreatedScheduleIds = createdIds,
                Message = $"Đã clone {createdIds.Count} lịch học" + (skippedCount > 0 ? $" (bỏ qua {skippedCount} lịch)" : string.Empty) + "."
            };
        }
    }
}
