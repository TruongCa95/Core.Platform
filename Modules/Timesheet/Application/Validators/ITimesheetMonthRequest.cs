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
    /// <summary>A month-closing request: the month it is about.</summary>
    public interface ITimesheetMonthRequest
    {
        int Year { get; }
        int Month { get; }
    }
}
