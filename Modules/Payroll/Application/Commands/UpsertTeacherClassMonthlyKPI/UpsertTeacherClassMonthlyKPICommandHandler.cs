using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Modules.Payroll.Application.Commands.UpsertTeacherClassMonthlyKPI
{
    public class UpsertTeacherClassMonthlyKPICommandHandler : IRequestHandler<UpsertTeacherClassMonthlyKPICommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;

        public UpsertTeacherClassMonthlyKPICommandHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
        }

        public async Task<Guid> Handle(UpsertTeacherClassMonthlyKPICommand request, CancellationToken cancellationToken)
        {
            var classroom = await _classrooms.FindAsync(request.ClassroomId, cancellationToken)
                            ?? throw new KeyNotFoundException("Không tìm thấy lớp học.");
            if (classroom.IsDeleted || classroom.Status != Domain.Enums.ClassRoomStatusEnums.Active)
            {
                throw new ArgumentException("Chỉ được đánh giá KPI cho các lớp học có trạng thái Hoạt động.");
            }

            var existing = await _unitOfWork.TeacherClassMonthlyKPIs.GetAll()
                .FirstOrDefaultAsync(x => x.ClassroomId == request.ClassroomId 
                                       && x.Year == request.Year 
                                       && x.Month == request.Month, cancellationToken);

            if (existing != null)
            {
                existing.KPI = request.KPI;
                existing.Note = request.Note ?? string.Empty;
                existing.IsActive = true;
                existing.UpdatedDate = DateTime.UtcNow;
                await _unitOfWork.TeacherClassMonthlyKPIs.UpdateAsync(existing);
                await _unitOfWork.CompleteAsync();
                return existing.Id;
            }
            else
            {
                var newEntity = new TeacherClassMonthlyKPI
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = request.ClassroomId,
                    Year = request.Year,
                    Month = request.Month,
                    KPI = request.KPI,
                    Note = request.Note ?? string.Empty,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    UpdatedDate = DateTime.UtcNow
                };
                await _unitOfWork.TeacherClassMonthlyKPIs.AddAsync(newEntity);
                await _unitOfWork.CompleteAsync();
                return newEntity.Id;
            }
        }
    }
}
