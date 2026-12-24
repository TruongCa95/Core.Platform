using System.Data;
using Domain.Entities.Organization;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;
using Modules.Organization.Application.Services;

namespace Modules.Organization.Application.Commands.SaveEmployee
{
    public sealed class SaveEmployeeCommandHandler : IRequestHandler<SaveEmployeeCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly OrganizationAuditLog _log;

        public SaveEmployeeCommandHandler(IUnitOfWork unitOfWork, OrganizationAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _log = log;
        }

        public async Task<Guid> Handle(SaveEmployeeCommand request, CancellationToken cancellationToken)
        {
            var code = request.Code.Trim();
            if (await _unitOfWork.Employees.GetAll().AnyAsync(e => e.Code == code && e.Id != request.Id, cancellationToken))
                throw new DuplicateNameException(string.Format(OrganizationMessages.EmployeeCodeExists, code));
            if (request.UserId is { } userId)
            {
                // One record per person: a login belongs to at most one employee.
                var linked = await _unitOfWork.Employees.GetAll()
                    .Where(e => e.UserId == userId && e.Id != request.Id).Select(e => e.Code).FirstOrDefaultAsync(cancellationToken);
                if (linked != null) throw new DuplicateNameException(string.Format(OrganizationMessages.LoginAlreadyLinked, linked));
            }

            Employee employee;
            string? before = null;
            if (request.Id is { } id)
            {
                employee = await _unitOfWork.Employees.GetByIdAsync(id) ?? throw new KeyNotFoundException(OrganizationMessages.EmployeeNotFound);
                before = OrganizationAuditLog.Describe(employee);
            }
            else
            {
                employee = new Employee();
                await _unitOfWork.Employees.AddAsync(employee);
            }

            employee.Code = code;
            employee.FullName = request.FullName.Trim();
            employee.UserId = request.UserId;
            employee.Status = request.Status;
            employee.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            employee.UpdatedDate = DateTime.UtcNow;

            await _log.EmployeeAsync(employee, before, created: before == null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return employee.Id;
        }
    }
}
