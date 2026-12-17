using BuildingBlocks.Helpers;
using Domain.Entities.TimeSheet;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>"Đã dạy xong": set by the teacher from the session's day on; only marked sessions are paid.</summary>
    public class SessionCompletionTests
    {
        [Fact]
        public void ASessionCannotBeConfirmedAheadOfItsDay()
        {
            var tomorrow = VietnamTime.Today.AddDays(1);
            Assert.False(TimesheetCompletionRules.IsAllowed(isCompleted: true, tomorrow));
            Assert.True(TimesheetCompletionRules.IsAllowed(isCompleted: true, VietnamTime.Today));
            Assert.True(TimesheetCompletionRules.IsAllowed(isCompleted: true, VietnamTime.Today.AddDays(-3)));
            // A future session can always be saved unconfirmed.
            Assert.True(TimesheetCompletionRules.IsAllowed(isCompleted: false, tomorrow));
        }

        [Fact]
        public void ConfirmingAgainKeepsTheFirstConfirmation()
        {
            var session = new TimeSheet();
            SessionCompletion.Apply(session, true, "an");
            var first = session.CompletedAt;

            SessionCompletion.Apply(session, true, "binh");

            Assert.Equal((first, "an"), (session.CompletedAt, session.CompletedBy));
        }

        [Fact]
        public void TakingTheMarkBackMakesTheSessionUnconfirmed()
        {
            var session = new TimeSheet();
            SessionCompletion.Apply(session, true, "an");

            SessionCompletion.Apply(session, false, "an");

            Assert.Equal((null, string.Empty), (session.CompletedAt, session.CompletedBy));
        }
    }
}
