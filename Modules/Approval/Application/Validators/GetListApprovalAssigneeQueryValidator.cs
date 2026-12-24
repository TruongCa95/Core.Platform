using FluentValidation;
using Modules.Approval.Application.Queries.GetListApprovalAssignee;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class GetListApprovalAssigneeQueryValidator : AbstractValidator<GetListApprovalAssigneeQuery>
    {
        public GetListApprovalAssigneeQueryValidator()
        {
            RuleFor(x => x.InstanceId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
        }
    }
}
