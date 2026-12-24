using FluentValidation;
using Modules.Approval.Application.Commands.PublishApprovalVersion;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class PublishApprovalVersionCommandValidator : AbstractValidator<PublishApprovalVersionCommand>
    {
        public PublishApprovalVersionCommandValidator()
        {
            RuleFor(x => x.DefinitionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.VersionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.Samples).Must(s => s.Count <= 20).WithMessage(ApprovalMessages.SamplesTooMany);
        }
    }
}
