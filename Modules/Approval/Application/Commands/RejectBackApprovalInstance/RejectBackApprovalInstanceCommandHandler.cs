using Domain.Repositories;
using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.RejectBackApprovalInstance
{
    public sealed class RejectBackApprovalInstanceCommandHandler : IRequestHandler<RejectBackApprovalInstanceCommand, ApprovalActionResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalRuntime _runtime;

        public RejectBackApprovalInstanceCommandHandler(IUnitOfWork unitOfWork, IApprovalRuntime runtime)
        {
            _unitOfWork = unitOfWork;
            _runtime = runtime;
        }

        public async Task<ApprovalActionResult> Handle(RejectBackApprovalInstanceCommand request, CancellationToken cancellationToken)
        {
            var outcome = await _runtime.RejectBackAsync(request.InstanceId, request.InstanceVersion, request.Reason, cancellationToken);
            // One save for everything staged, even when the request is then refused (a candidate who lost eligibility loses access).
            await _unitOfWork.CompleteAsync();
            if (outcome.RefuseAfterSave != null) throw outcome.RefuseAfterSave;
            return outcome.Result;
        }
    }
}
