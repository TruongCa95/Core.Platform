using FluentValidation;
using Modules.Approval.Application.Queries.SimulateApprovalVersion;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class SimulateApprovalVersionQueryValidator : AbstractValidator<SimulateApprovalVersionQuery>
    {
        public SimulateApprovalVersionQueryValidator()
        {
            RuleFor(x => x.DefinitionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.VersionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.Samples).Must(s => s.Count >= 1 && s.Count <= 20).WithMessage(ApprovalMessages.SamplesTooMany);
        }
    }
}
