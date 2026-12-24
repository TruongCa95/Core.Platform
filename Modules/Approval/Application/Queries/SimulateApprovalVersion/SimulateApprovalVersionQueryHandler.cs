using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.SimulateApprovalVersion
{
    public sealed class SimulateApprovalVersionQueryHandler : IRequestHandler<SimulateApprovalVersionQuery, SimulateApprovalVersionQueryResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalSimulator _simulator;

        public SimulateApprovalVersionQueryHandler(IUnitOfWork unitOfWork, IApprovalSimulator simulator)
        {
            _unitOfWork = unitOfWork;
            _simulator = simulator;
        }

        public async Task<SimulateApprovalVersionQueryResult> Handle(SimulateApprovalVersionQuery request, CancellationToken cancellationToken)
        {
            var version = await _unitOfWork.ApprovalDefinitionVersions.GetAll().FirstOrDefaultAsync(v => v.Id == request.VersionId && v.DefinitionId == request.DefinitionId, cancellationToken)
                          ?? throw new KeyNotFoundException(ApprovalMessages.VersionNotFound);
            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == version.Id).OrderBy(l => l.Order).ToListAsync(cancellationToken);
            var result = new SimulateApprovalVersionQueryResult();
            foreach (var sample in request.Samples) result.Samples.Add((await _simulator.SimulateAsync(levels, sample, cancellationToken)).ToList());
            return result;
        }
    }
}
