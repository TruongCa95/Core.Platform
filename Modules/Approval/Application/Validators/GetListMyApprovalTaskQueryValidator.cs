using FluentValidation;
using Modules.Approval.Application.Queries.GetListMyApprovalTask;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class GetListMyApprovalTaskQueryValidator : AbstractValidator<GetListMyApprovalTaskQuery>
    {
        public GetListMyApprovalTaskQueryValidator()
        {
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage(ApprovalMessages.PageInvalid);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage(ApprovalMessages.PageInvalid);
        }
    }
}
