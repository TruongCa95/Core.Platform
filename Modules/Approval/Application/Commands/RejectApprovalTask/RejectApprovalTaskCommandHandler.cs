using Domain.Repositories;
using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.RejectApprovalTask
{
    public sealed class RejectApprovalTaskCommandHandler : IRequestHandler<RejectApprovalTaskCommand, ApprovalActionResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalRuntime _runtime;

        public RejectApprovalTaskCommandHandler(IUnitOfWork unitOfWork, IApprovalRuntime runtime)
        {
            _unitOfWork = unitOfWork;
            _runtime = runtime;
        }

        public async Task<ApprovalActionResult> Handle(RejectApprovalTaskCommand request, CancellationToken cancellationToken)
        {
            var outcome = await _runtime.RejectAsync(request.TaskId, request.TaskVersion, request.IdempotencyKey, request.Reason, cancellationToken);
            // One save for everything staged, even when the request is then refused (a candidate who lost eligibility loses access).
            await _unitOfWork.CompleteAsync();
            if (outcome.RefuseAfterSave != null) throw outcome.RefuseAfterSave;
            return outcome.Result;
        }
    }
}
