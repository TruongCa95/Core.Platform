using BuildingBlocks.Identity;
using Domain.Entities.Payroll;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Microsoft.EntityFrameworkCore;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Commands.UpsertRevenueEntry
{
    public class UpsertRevenueEntryCommandHandler : IRequestHandler<UpsertRevenueEntryCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IClassroomQueries _classrooms;

        public UpsertRevenueEntryCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IClassroomQueries classrooms)
        {
            _classrooms = classrooms;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<Guid> Handle(UpsertRevenueEntryCommand request, CancellationToken cancellationToken)
        {
            if (request.ClassroomId is { } classId)
            {
                if (await _classrooms.FindAsync(classId, cancellationToken) == null) throw new KeyNotFoundException("Không tìm thấy lớp học.");
            }

            var user = await _currentUser.GetAsync(cancellationToken);
            RevenueEntry? entry = null;
            if (request.Id is { } id && id != Guid.Empty)
            {
                // Tracked, as it is changed.
                entry = await _unitOfWork.RevenueEntries.GetListByCondition(e => e.Id == id && e.IsActive).FirstOrDefaultAsync(cancellationToken)
                        ?? throw new KeyNotFoundException("Không tìm thấy khoản doanh thu.");
            }

            var isNew = entry == null;
            entry ??= new RevenueEntry { CreatedBy = user.Username, CreatedDate = DateTime.UtcNow };
            entry.Year = request.Year;
            entry.Month = request.Month;
            entry.ClassroomId = request.ClassroomId;
            entry.Amount = request.Amount;
            entry.Note = request.Note?.Trim() ?? string.Empty;
            entry.UpdatedBy = user.Username;
            entry.UpdatedDate = DateTime.UtcNow;

            // AddAsync saves at once, so a new row is added only once it is filled in.
            if (isNew) await _unitOfWork.RevenueEntries.AddAsync(entry);
            await _unitOfWork.CompleteAsync();
            return entry.Id;
        }
    }
}
