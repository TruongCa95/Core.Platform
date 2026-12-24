using FluentValidation;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Queries.GetListApprovalShadowRun;

namespace Modules.Approval.Application.Validators
{
    public sealed class GetListApprovalShadowRunQueryValidator : AbstractValidator<GetListApprovalShadowRunQuery>
    {
        public GetListApprovalShadowRunQueryValidator()
        {
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage(ApprovalMessages.PageInvalid);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage(ApprovalMessages.PageInvalid);
        }
    }
}
