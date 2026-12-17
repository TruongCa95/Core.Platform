using Modules.Classroom.Contracts;
using Modules.Student.Contracts;
using FluentValidation;
using Modules.Timesheet.Application.Commands.CreateTimeSheets;

namespace Modules.Timesheet.Application.Validators
{
    public class CreateTimesheetCommandValidator : AbstractValidator<CreateTimesheetCommand>
    {
        public CreateTimesheetCommandValidator(IClassroomQueries classrooms, IStudentQueries students)
        {
            TimesheetStudentCountRules.Apply(this, classrooms, students, x => x.Classrooms, x => x.TimesheetReviews);

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description is required.")
                .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");

            RuleFor(x => x.Date)
                .NotEmpty().WithMessage("Date is required.");

            TimesheetCompletionRules.Apply(this, x => x.IsCompleted, x => x.Date);
        }
    }
}
