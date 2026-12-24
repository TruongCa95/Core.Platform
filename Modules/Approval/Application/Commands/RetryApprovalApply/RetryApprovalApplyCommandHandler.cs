using Domain.Repositories;
using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.RetryApprovalApply
{
    public sealed class RetryApprovalApplyCommandHandler : IRequestHandler<RetryApprovalApplyCommand, ApprovalActionResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalRuntime _runtime;

        public RetryApprovalApplyCommandHandler(IUnitOfWork unitOfWork, IApprovalRuntime runtime)
        {
            _unitOfWork = unitOfWork;
            _runtime = runtime;
        }

        public async Task<ApprovalActionResult> Handle(RetryApprovalApplyCommand request, CancellationToken cancellationToken)
        {
            var outcome = await _runtime.RetryApplyAsync(request.InstanceId, request.InstanceVersion, cancellationToken);
            // One save for everything staged, even when the request is then refused (a candidate who lost eligibility loses access).
            await _unitOfWork.CompleteAsync();
            if (outcome.RefuseAfterSave != null) throw outcome.RefuseAfterSave;
            return outcome.Result;
        }
    }
}
