using FluentValidation;
using Modules.Approval.Application.Queries.GetListApprovalMonitor;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class GetListApprovalMonitorQueryValidator : AbstractValidator<GetListApprovalMonitorQuery>
    {
        public GetListApprovalMonitorQueryValidator()
        {
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage(ApprovalMessages.PageInvalid);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage(ApprovalMessages.PageInvalid);
        }
    }
}
