using FluentValidation;
using Modules.Approval.Application.Queries.GetApprovalVersion;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class GetApprovalVersionQueryValidator : AbstractValidator<GetApprovalVersionQuery>
    {
        public GetApprovalVersionQueryValidator()
        {
            RuleFor(x => x.DefinitionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.VersionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
        }
    }
}
