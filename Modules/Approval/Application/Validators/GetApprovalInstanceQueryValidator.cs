using FluentValidation;
using Modules.Approval.Application.Queries.GetApprovalInstance;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class GetApprovalInstanceQueryValidator : AbstractValidator<GetApprovalInstanceQuery>
    {
        public GetApprovalInstanceQueryValidator()
        {
            RuleFor(x => x.InstanceId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
        }
    }
}
