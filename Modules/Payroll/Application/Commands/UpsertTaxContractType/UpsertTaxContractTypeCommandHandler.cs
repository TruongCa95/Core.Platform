using Domain.Entities.Payroll;
using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using Microsoft.EntityFrameworkCore;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Commands.UpsertTaxContractType
{
    public class UpsertTaxContractTypeCommandHandler : IRequestHandler<UpsertTaxContractTypeCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public UpsertTaxContractTypeCommandHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<Guid> Handle(UpsertTaxContractTypeCommand request, CancellationToken cancellationToken)
        {
            var code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
            var name = (request.Name ?? string.Empty).Trim();

            var duplicate = await _unitOfWork.TaxContractTypes.GetAll().AnyAsync(t => t.Code == code && t.Id != request.Id, cancellationToken);
            if (duplicate) throw new ArgumentException($"Mã loại hợp đồng {code} đã tồn tại.");

            // Entities to change are loaded with GetListByCondition, which is tracked; GetAll() is not.
            TaxContractType? type = null;
            if (request.Id is { } id && id != Guid.Empty)
            {
                type = await _unitOfWork.TaxContractTypes.GetListByCondition(t => t.Id == id && t.IsActive).FirstOrDefaultAsync(cancellationToken)
                       ?? throw new KeyNotFoundException("Không tìm thấy loại hợp đồng.");
                if (type.IsDefault && !request.IsDefault)
                    throw new ArgumentException("Phải luôn có một loại mặc định. Hãy đặt loại khác làm mặc định trước.");
            }

            var isNew = type == null;
            type ??= new TaxContractType { CreatedDate = DateTime.UtcNow };

            var oldDefaults = new List<TaxContractType>();
            if (request.IsDefault && !type.IsDefault)
            {
                var typeId = type.Id;
                oldDefaults = await _unitOfWork.TaxContractTypes.GetListByCondition(t => t.IsDefault && t.Id != typeId).ToListAsync(cancellationToken);
                await EnsureDefaultChangeKeepsLockedMonthsAsync(oldDefaults, typeId, cancellationToken);
            }

            type.Code = code;
            type.Name = name;
            type.Description = request.Description?.Trim() ?? string.Empty;
            type.DisplayOrder = request.DisplayOrder;
            type.UpdatedDate = DateTime.UtcNow;
            if (request.IsDefault && !type.IsDefault)
            {
                foreach (var other in oldDefaults)
                {
                    other.IsDefault = false;
                    other.UpdatedDate = DateTime.UtcNow;
                }
                type.IsDefault = true;
            }

            // AddAsync saves at once, so a new row is added only once it is filled in.
            if (isNew) await _unitOfWork.TaxContractTypes.AddAsync(type);
            await _unitOfWork.CompleteAsync();
            return type.Id;
        }

        /// <summary>
        /// Teachers without a profile use the default type, in every month. Moving the default therefore changes locked
        /// months too, unless both types withhold the same way in each of them.
        /// </summary>
        private async Task EnsureDefaultChangeKeepsLockedMonthsAsync(List<TaxContractType> oldDefaults, Guid newDefaultId, CancellationToken cancellationToken)
        {
            var locked = await LockedMonthsAsync(_timesheets, cancellationToken);
            if (locked.Count == 0) return;

            var ids = oldDefaults.Select(t => t.Id).Append(newDefaultId).ToList();
            var rules = await _unitOfWork.TaxRules.GetAll().Where(r => r.IsActive && ids.Contains(r.ContractTypeId)).ToListAsync(cancellationToken);
            var after = rules.Where(r => r.ContractTypeId == newDefaultId).Select(ToVersion).ToList();
            foreach (var old in oldDefaults)
            {
                var before = rules.Where(r => r.ContractTypeId == old.Id).Select(ToVersion).ToList();
                EnsureLockedMonthsUnchanged(locked, before, after, "loại hợp đồng mặc định (cách tính của giáo viên chưa được gán)");
            }
        }
    }
}
