using FluentValidation;
using Modules.Approval.Application.Commands.SaveApprovalDraft;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class SaveApprovalDraftCommandValidator : AbstractValidator<SaveApprovalDraftCommand>
    {
        public SaveApprovalDraftCommandValidator()
        {
            RuleFor(x => x.DefinitionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.VersionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.Levels).Must(l => l.Count <= 10).WithMessage(ApprovalMessages.LevelsTooMany);
            RuleForEach(x => x.Levels).Must(l => !string.IsNullOrWhiteSpace(l.Label) && l.Label.Length <= 100 && l.UserIds.Count <= 10 && l.PoolCap is >= 1 and <= 50
                                                  && l.RoleCodes.Count <= 20 && (l.ResolverCode == null || l.ResolverCode.Length <= 60)).WithMessage(ApprovalMessages.LevelInvalid);
        }
    }
}
