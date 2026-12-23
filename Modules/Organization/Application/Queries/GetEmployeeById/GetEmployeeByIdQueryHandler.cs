using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Services;
using Modules.Organization.Application.Messages;
using Modules.Organization.Application.Queries.GetListEmployee;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Queries.GetEmployeeById
{
    public sealed class GetEmployeeByIdQueryHandler : IRequestHandler<GetEmployeeByIdQuery, EmployeeResult>
    {
        private readonly IPermissionService _permissions;
        private readonly IEmployeeReader _employees;

        public GetEmployeeByIdQueryHandler(IPermissionService permissions, IEmployeeReader employees)
        {
            _permissions = permissions;
            _employees = employees;
        }

        public async Task<EmployeeResult> Handle(GetEmployeeByIdQuery request, CancellationToken cancellationToken)
        {
            // Out of scope looks the same as missing (404), so ids of other units' staff reveal nothing.
            var employee = await _employees.Visible(request.Scope).FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken)
                           ?? throw new KeyNotFoundException(OrganizationMessages.EmployeeNotFound);
            var assignmentScope = await _permissions.GetScopeAsync(OrganizationAuthorizationCatalog.AssignmentManage, cancellationToken);
            return (await _employees.ToResultsAsync(new[] { employee }, assignmentScope, cancellationToken)).Single();
        }
    }
}
