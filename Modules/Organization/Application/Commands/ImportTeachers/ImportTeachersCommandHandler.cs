using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using Domain.Entities.Organization;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;
using Modules.Organization.Application.Services;
using Modules.Organization.Contracts;

namespace Modules.Organization.Application.Commands.ImportTeachers
{
    public sealed class ImportTeachersCommandHandler : IRequestHandler<ImportTeachersCommand, ImportTeachersResult>
    {
        /// <summary>Marks the rows this import created, so they can be found (and removed) as a batch.</summary>
        public const string CreatedByImport = "import-teachers";

        private const int MaxCodeLength = 30;

        private readonly IUnitOfWork _unitOfWork;
        private readonly ITeachingHistorySource _history;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        private readonly OrganizationAuditLog _log;

        public ImportTeachersCommandHandler(IUnitOfWork unitOfWork, ITeachingHistorySource history, IUserDirectory directory, ITenantContext tenant,
            OrganizationAuditLog log)
        {
            _log = log;
            _unitOfWork = unitOfWork;
            _history = history;
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<ImportTeachersResult> Handle(ImportTeachersCommand request, CancellationToken cancellationToken)
        {
            var tenant = _tenant.TenantId;
            if (string.IsNullOrWhiteSpace(tenant)) throw new OperationNotAllowedException(SharedMessages.TenantUnknown);
            if (!await _unitOfWork.Positions.GetAll().AnyAsync(p => p.Id == request.PositionId && p.IsActive, cancellationToken))
                throw new KeyNotFoundException(OrganizationMessages.PositionNotFound);

            var history = await _history.GetTeachingHistoryAsync(cancellationToken);
            var teacherIds = history.Select(h => h.TeacherId).Where(id => id != Guid.Empty).Distinct().ToList();
            var linked = (await _unitOfWork.Employees.GetAll()
                    .Where(e => e.UserId != null && teacherIds.Contains(e.UserId.Value))
                    .Select(e => e.UserId)
                    .ToListAsync(cancellationToken))
                .OfType<Guid>().ToHashSet();
            var toCreate = teacherIds.Where(id => !linked.Contains(id)).ToList();
            var users = (await _directory.GetByIdsAsync(tenant, toCreate, cancellationToken)).ToDictionary(u => u.Id);
            var codes = (await _unitOfWork.Employees.GetAll().Select(e => e.Code).ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var created = 0;
            var assignmentsCreated = 0;
            var withoutCenter = new List<Guid>();
            var notInDirectory = new List<Guid>();
            foreach (var teacherId in toCreate)
            {
                if (!users.TryGetValue(teacherId, out var user))
                {
                    notInDirectory.Add(teacherId);
                    continue;
                }

                var employee = new Employee
                {
                    Code = UniqueCode(user.Username, codes),
                    FullName = user.DisplayName,
                    UserId = teacherId,
                    CreatedBy = CreatedByImport,
                };
                await _unitOfWork.Employees.AddAsync(employee);
                created++;

                var centers = history.Where(h => h.TeacherId == teacherId && h.OrgUnitId != null)
                    .GroupBy(h => h.OrgUnitId.GetValueOrDefault())
                    .Select(g => (OrgUnitId: g.Key, From: g.Min(h => h.FirstDay?.Date ?? VietnamTime.FromUtc(h.ClassCreatedOn).Date)))
                    .ToList();
                if (centers.Count == 0) withoutCenter.Add(teacherId);
                foreach (var (orgUnitId, from) in centers)
                {
                    await _unitOfWork.EmployeeAssignments.AddAsync(new EmployeeAssignment
                    {
                        EmployeeId = employee.Id,
                        OrgUnitId = orgUnitId,
                        PositionId = request.PositionId,
                        EffectiveFrom = from,
                        CreatedBy = CreatedByImport,
                    });
                    assignmentsCreated++;
                }
            }

            if (created > 0) await _log.ImportedAsync(created, assignmentsCreated, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new ImportTeachersResult(created, assignmentsCreated, linked.Count, withoutCenter, notInDirectory);
        }

        /// <summary>The login name in upper case, made unique in the tenant with a numeric suffix when taken.</summary>
        private string UniqueCode(string username, ISet<string> taken)
        {
            var baseCode = (string.IsNullOrWhiteSpace(username) ? Guid.NewGuid().ToString("N") : username.Trim()).ToUpperInvariant();
            if (baseCode.Length > MaxCodeLength) baseCode = baseCode[..MaxCodeLength];
            var code = baseCode;
            for (var n = 2; !taken.Add(code); n++)
            {
                var suffix = "-" + n;
                code = baseCode[..Math.Min(baseCode.Length, MaxCodeLength - suffix.Length)] + suffix;
            }
            return code;
        }
    }
}
