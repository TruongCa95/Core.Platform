using Domain.Entities.Payroll;
using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using Microsoft.EntityFrameworkCore;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile
{
    public class UpsertTeacherTaxProfileCommandHandler : IRequestHandler<UpsertTeacherTaxProfileCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public UpsertTeacherTaxProfileCommandHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<Guid> Handle(UpsertTeacherTaxProfileCommand request, CancellationToken cancellationToken)
        {

            // Entities to change are loaded with GetListByCondition, which is tracked; GetAll() is not.
            TeacherTaxProfile? edited = null;
            if (request.Id is { } id && id != Guid.Empty)
            {
                edited = await _unitOfWork.TeacherTaxProfiles.GetListByCondition(p => p.Id == id && p.IsActive).FirstOrDefaultAsync(cancellationToken)
                         ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ thuế.");
            }
            var teacherId = edited?.TeacherId ?? request.TeacherId;
            var typeExists = await _unitOfWork.TaxContractTypes.GetAll().AnyAsync(t => t.Id == request.ContractTypeId && t.IsActive, cancellationToken);
            if (!typeExists) throw new KeyNotFoundException("Không tìm thấy loại hợp đồng.");

            var series = await _unitOfWork.TeacherTaxProfiles.GetListByCondition(p => p.TeacherId == teacherId).ToListAsync(cancellationToken);
            var start = Ym(request.EffectiveYear, request.EffectiveMonth);
            var sameMonth = series.FirstOrDefault(p => p.IsActive && p.Id != edited?.Id && Ym(p.EffectiveYear, p.EffectiveMonth) == start);
            if (edited != null && sameMonth != null)
                throw new ArgumentException($"Giáo viên đã có thay đổi áp dụng từ tháng {MonthLabel(start)}. Hãy sửa thay đổi đó hoặc chọn tháng khác.");

            // A new version in a month that already has one replaces it.
            var target = edited ?? sameMonth;

            var before = series.Where(p => p.IsActive).Select(ToVersion).ToList();
            var after = before.Where(v => v.Id != target?.Id)
                .Append(new TaxVersion(target?.Id ?? Guid.Empty, start, ProfileMeaning(request.ContractTypeId, request.Dependents)))
                .ToList();
            EnsureLockedMonthsUnchanged(await LockedMonthsAsync(_timesheets, cancellationToken), before, after, "loại hợp đồng của giáo viên");

            // The (teacher, month) index is unique and counts deleted versions too, so a deleted version in that month is
            // reused. A version moved there leaves its own row deleted (all of this is one save, so no row is removed).
            var deletedInMonth = series.FirstOrDefault(p => !p.IsActive && Ym(p.EffectiveYear, p.EffectiveMonth) == start);
            if (deletedInMonth != null)
            {
                if (target != null)
                {
                    target.IsActive = false;
                    target.UpdatedDate = DateTime.UtcNow;
                }
                target = deletedInMonth;
            }

            var isNew = target == null;
            var profile = target ?? new TeacherTaxProfile { TeacherId = teacherId, CreatedDate = DateTime.UtcNow };
            profile.IsActive = true;
            profile.EffectiveYear = request.EffectiveYear;
            profile.EffectiveMonth = request.EffectiveMonth;
            profile.ContractTypeId = request.ContractTypeId;
            profile.Dependents = request.Dependents;
            profile.Note = request.Note?.Trim() ?? string.Empty;
            profile.UpdatedDate = DateTime.UtcNow;

            // AddAsync saves at once, so a new row is added only once it is filled in.
            if (isNew) await _unitOfWork.TeacherTaxProfiles.AddAsync(profile);
            await _unitOfWork.CompleteAsync();
            return profile.Id;
        }
    }
}
