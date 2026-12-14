using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Modules.Classroom.Application.Commands.UpdateClassrooms
{
    public class UpdateClassroomCommandHandler : IRequestHandler<UpdateClassroomCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdateClassroomCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(UpdateClassroomCommand request, CancellationToken cancellationToken)
        {
            var classroom = await _unitOfWork.Classrooms.GetOne(x => x.IsActive && x.Id == request.Id);
            if (classroom == null)
            {
                return false;
            }

            // When the class code changes, make sure no other active classroom already uses it.
            if (!string.IsNullOrWhiteSpace(request.ClassCode) && request.ClassCode != classroom.ClassCode)
            {
                var duplicate = await _unitOfWork.Classrooms
                    .GetOne(x => x.IsActive && x.Id != request.Id && x.ClassCode == request.ClassCode);
                if (duplicate != null)
                {
                    throw new DuplicateNameException();
                }
                classroom.ClassCode = request.ClassCode;
            }

            // A level change (e.g. moving to the next school year) must not re-price sessions already taught:
            // freeze the old level on every session up to today. Later sessions keep following the class.
            if (classroom.Level != request.Level)
            {
                var endOfToday = DateTime.Today.AddDays(1);
                var classroomId = classroom.Id;
                var pastIds = await (
                        from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                        join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                        where r.ClassRoomId == classroomId && r.Level == null && ts.Date < endOfToday
                        select r.Id)
                    .ToListAsync(cancellationToken);

                if (pastIds.Count > 0)
                {
                    var past = await _unitOfWork.ClassRoomTimeSheets
                        .GetListByConditionAsync(x => pastIds.Contains(x.Id));
                    foreach (var link in past)
                    {
                        link.Level = classroom.Level; // still the OLD level here
                    }
                    await _unitOfWork.ClassRoomTimeSheets.UpdateByIdsAsync(past);
                }
            }

            classroom.ClassName = request.ClassName ?? string.Empty;
            classroom.Location = request.Location ?? string.Empty;
            classroom.NumberOfStudent = request.NumberOfStudent;
            classroom.Level = request.Level;
            classroom.Status = request.Status;
            classroom.Allowance = request.Allowance;
            classroom.TeacherId = request.TeacherId;
            classroom.UpdatedDate = DateTime.UtcNow;

            await _unitOfWork.Classrooms.UpdateAsync(classroom);

            // Synchronize StudentClasses for this classroom when Admin updates TeacherId
            if (request.TeacherId.HasValue)
            {
                var studentClasses = await _unitOfWork.StudentClasses.GetListByConditionAsync(x => x.IsActive && x.ClassId == classroom.Id);
                foreach (var sc in studentClasses)
                {
                    sc.TeacherId = request.TeacherId;
                    await _unitOfWork.StudentClasses.UpdateAsync(sc);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
