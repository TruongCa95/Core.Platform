using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Queries.GetListTeacherTaxProfile
{
    public class GetListTeacherTaxProfileQueryHandler : IRequestHandler<GetListTeacherTaxProfileQuery, List<TeacherTaxProfileDTO>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public GetListTeacherTaxProfileQueryHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<List<TeacherTaxProfileDTO>> Handle(GetListTeacherTaxProfileQuery request, CancellationToken cancellationToken)
        {
            var profiles = await _unitOfWork.TeacherTaxProfiles.GetAll().Where(p => p.IsActive).ToListAsync(cancellationToken);
            var locked = await LockedMonthsAsync(_timesheets, cancellationToken);
            var startsByTeacher = profiles.GroupBy(p => p.TeacherId)
                .ToDictionary(g => g.Key, g => g.Select(p => Ym(p.EffectiveYear, p.EffectiveMonth)).ToList());

            return profiles
                .OrderBy(p => p.TeacherId).ThenByDescending(p => Ym(p.EffectiveYear, p.EffectiveMonth))
                .Select(p => new TeacherTaxProfileDTO(
                    p.Id, p.TeacherId, p.ContractTypeId, p.Dependents, p.EffectiveYear, p.EffectiveMonth, p.Note,
                    IsEditable(Ym(p.EffectiveYear, p.EffectiveMonth), startsByTeacher[p.TeacherId], locked)))
                .ToList();
        }
    }
}
