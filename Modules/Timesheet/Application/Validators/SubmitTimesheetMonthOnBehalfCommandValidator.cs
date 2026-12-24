using FluentValidation;
using Modules.Timesheet.Application.Commands.SubmitTimesheetMonthOnBehalf;
using Modules.Timesheet.Application.Messages;

namespace Modules.Timesheet.Application.Validators
{
    public sealed class SubmitTimesheetMonthOnBehalfCommandValidator : TimesheetMonthValidator<SubmitTimesheetMonthOnBehalfCommand>
    {
        public SubmitTimesheetMonthOnBehalfCommandValidator()
        {
            RuleFor(x => x.TeacherId).NotEmpty().WithMessage(TimesheetMessages.ApprovalSubjectMissing);
            RuleFor(x => x.ReasonCode).NotEmpty().MaximumLength(40).WithMessage(TimesheetMessages.ApprovalOnBehalfReasonInvalid);
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(TimesheetMessages.ApprovalOnBehalfNoteTooLong);
        }
    }
}
