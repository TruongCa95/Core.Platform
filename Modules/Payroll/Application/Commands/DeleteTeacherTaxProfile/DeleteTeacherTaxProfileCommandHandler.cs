using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using Microsoft.EntityFrameworkCore;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Commands.DeleteTeacherTaxProfile
{
    public class DeleteTeacherTaxProfileCommandHandler : IRequestHandler<DeleteTeacherTaxProfileCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public DeleteTeacherTaxProfileCommandHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<bool> Handle(DeleteTeacherTaxProfileCommand request, CancellationToken cancellationToken)
        {
            var profile = await _unitOfWork.TeacherTaxProfiles.GetListByCondition(p => p.Id == request.Id && p.IsActive).FirstOrDefaultAsync(cancellationToken);
            if (profile == null) return false;

            var series = await _unitOfWork.TeacherTaxProfiles.GetAll()
                .Where(p => p.IsActive && p.TeacherId == profile.TeacherId).ToListAsync(cancellationToken);
            var before = series.Select(ToVersion).ToList();
            var after = before.Where(v => v.Id != profile.Id).ToList();
            EnsureLockedMonthsUnchanged(await LockedMonthsAsync(_timesheets, cancellationToken), before, after, "loại hợp đồng của giáo viên");

            profile.IsActive = false;
            profile.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
