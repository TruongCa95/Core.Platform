using BuildingBlocks.Identity;
using Domain.Enums;
using Modules.Timesheet.Application.Services;
using Xunit;

namespace TimeSheetManagement.Tests
{
    public class TimesheetLockRulesTests
    {
        [Fact]
        public void Teacher_can_edit_an_open_month()
            => Assert.True(TimesheetLockRules.CanEdit(isPrivileged: false, periodLocked: false, status: null));

        [Fact]
        public void Teacher_cannot_edit_a_locked_month()
            => Assert.False(TimesheetLockRules.CanEdit(false, true, null));

        [Theory]
        [InlineData(TimesheetSubmissionStatus.Submitted)]
        [InlineData(TimesheetSubmissionStatus.Finalized)]
        public void Teacher_cannot_edit_a_locked_month_after_submitting_or_finalizing(TimesheetSubmissionStatus status)
            => Assert.False(TimesheetLockRules.CanEdit(false, true, status));

        [Fact]
        public void Teacher_can_edit_a_locked_month_the_admin_reopened()
            => Assert.True(TimesheetLockRules.CanEdit(false, true, TimesheetSubmissionStatus.Reopened));

        [Fact]
        public void Admin_can_always_edit()
        {
            Assert.True(TimesheetLockRules.CanEdit(true, true, null));
            Assert.True(TimesheetLockRules.CanEdit(true, true, TimesheetSubmissionStatus.Finalized));
        }

        [Fact]
        public void Submit_needs_a_locked_month()
            => Assert.False(TimesheetLockRules.CanSubmit(periodLocked: false, status: null));

        [Theory]
        [InlineData(null)]
        [InlineData(TimesheetSubmissionStatus.Reopened)]
        public void Submit_is_allowed_on_a_locked_month_until_handed_in(TimesheetSubmissionStatus? status)
            => Assert.True(TimesheetLockRules.CanSubmit(true, status));

        [Theory]
        [InlineData(TimesheetSubmissionStatus.Submitted)]
        [InlineData(TimesheetSubmissionStatus.Finalized)]
        public void Submit_is_refused_once_handed_in_or_finalized(TimesheetSubmissionStatus status)
            => Assert.False(TimesheetLockRules.CanSubmit(true, status));

        [Theory]
        [InlineData("ADMIN", true)]
        [InlineData("manager", true)]
        [InlineData("DIRECTOR", true)]
        [InlineData("TEACHER", false)]
        [InlineData("TEACHING_ASSISTANT", false)]
        public void Only_admin_style_roles_are_privileged(string role, bool expected)
            => Assert.Equal(expected, AppRoles.IsPrivileged(new[] { role }));
    }
}
