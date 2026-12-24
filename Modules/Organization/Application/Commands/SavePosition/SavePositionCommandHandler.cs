using System.Data;
using Domain.Entities.Organization;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;
using Modules.Organization.Application.Services;

namespace Modules.Organization.Application.Commands.SavePosition
{
    public sealed class SavePositionCommandHandler : IRequestHandler<SavePositionCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly OrganizationAuditLog _log;

        public SavePositionCommandHandler(IUnitOfWork unitOfWork, OrganizationAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _log = log;
        }

        public async Task<Guid> Handle(SavePositionCommand request, CancellationToken cancellationToken)
        {
            var code = request.Code.Trim().ToUpperInvariant();
            if (await _unitOfWork.Positions.GetAll().AnyAsync(p => p.Code == code && p.Id != request.Id, cancellationToken))
                throw new DuplicateNameException(string.Format(OrganizationMessages.PositionCodeExists, code));

            Position position;
            string? before = null;
            if (request.Id is { } id)
            {
                position = await _unitOfWork.Positions.GetByIdAsync(id)
                           ?? throw new KeyNotFoundException(OrganizationMessages.PositionNotFound);
                before = OrganizationAuditLog.Describe(position);
            }
            else
            {
                position = new Position();
                await _unitOfWork.Positions.AddAsync(position);
            }

            position.Code = code;
            position.Name = request.Name.Trim();
            position.IsTeaching = request.IsTeaching;
            position.DisplayOrder = request.DisplayOrder;
            position.IsActive = request.IsActive;
            position.UpdatedDate = DateTime.UtcNow;

            await _log.PositionAsync(position, before, created: before == null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return position.Id;
        }
    }
}
