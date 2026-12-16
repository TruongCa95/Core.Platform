using BuildingBlocks.Helpers;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Authorization;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Validators
{
    /// <summary>The month must be a real one (shared by every month-closing command and query).</summary>
    public abstract class TimesheetMonthValidator<T> : AbstractValidator<T> where T : ITimesheetMonthRequest
    {
        protected TimesheetMonthValidator()
        {
            RuleFor(x => x).Must(x => CalendarMonth.IsValid(x.Year, x.Month))
                .WithMessage("Tháng hoặc năm không hợp lệ.");
        }
    }
}
