using FluentValidation;
using Modules.Notification.Application.Commands.CreateAnnouncement;
using static Modules.Notification.Application.Services.AnnouncementRules;

namespace Modules.Notification.Application.Validators
{
    public class CreateAnnouncementCommandValidator : AbstractValidator<CreateAnnouncementCommand>
    {
        public CreateAnnouncementCommandValidator()
        {
            RuleFor(x => x.Title)
                .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Vui lòng nhập tiêu đề và nội dung thông báo.")
                .Must(t => (t ?? string.Empty).Trim().Length <= MaxTitleLength)
                .WithMessage($"Tiêu đề tối đa {MaxTitleLength} ký tự, nội dung tối đa {MaxTextLength} ký tự.");

            RuleFor(x => x.Message)
                .Must(m => !string.IsNullOrWhiteSpace(m)).WithMessage("Vui lòng nhập tiêu đề và nội dung thông báo.")
                // Generous on the raw markup: the cleaned HTML is checked again by the handler.
                .Must(m => (m ?? string.Empty).Length <= MaxHtmlLength * 2).WithMessage("Nội dung thông báo quá dài.");

            RuleFor(x => x.Audience)
                .Must(a => a != null && AudienceTypes.Any(t => t.Equals(a.Type, StringComparison.OrdinalIgnoreCase)))
                .WithMessage("Đối tượng nhận thông báo không hợp lệ.");
        }
    }
}
