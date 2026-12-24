using Domain.Repositories;
using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.AssignApprovalTask
{
    public sealed class AssignApprovalTaskCommandHandler : IRequestHandler<AssignApprovalTaskCommand, ApprovalActionResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalRuntime _runtime;

        public AssignApprovalTaskCommandHandler(IUnitOfWork unitOfWork, IApprovalRuntime runtime)
        {
            _unitOfWork = unitOfWork;
            _runtime = runtime;
        }

        public async Task<ApprovalActionResult> Handle(AssignApprovalTaskCommand request, CancellationToken cancellationToken)
        {
            var outcome = await _runtime.AssignAsync(request.TaskId, request.TaskVersion, request.UserId, request.Reason, cancellationToken);
            // One save for everything staged, even when the request is then refused (a candidate who lost eligibility loses access).
            await _unitOfWork.CompleteAsync();
            if (outcome.RefuseAfterSave != null) throw outcome.RefuseAfterSave;
            return outcome.Result;
        }
    }
}
