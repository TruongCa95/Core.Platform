using Domain.Enums;
using Modules.Payroll.Contracts;
using Xunit;

namespace TimeSheetManagement.Tests.Payroll
{
    /// <summary>
    /// Regression guard for the per-session rate lookup (level × number of students recorded in the session). The HR
    /// extension must not change these semantics (invariant 8 of docs/task/README.md).
    /// </summary>
    public class SessionRatesTests
    {
        private static readonly SessionRates Rates = new(new[]
        {
            new SessionRate(LevelEnums.PrimarySchool, 1, 100_000m),
            new SessionRate(LevelEnums.PrimarySchool, 2, 150_000m),
            new SessionRate(LevelEnums.PrimarySchool, 5, 250_000m),
            new SessionRate(LevelEnums.HighSchool, 1, 200_000m),
            new SessionRate(LevelEnums.HighSchool, 3, 330_000.5m),
        });

        [Theory]
        [InlineData(LevelEnums.PrimarySchool, 1, 100_000)]
        [InlineData(LevelEnums.PrimarySchool, 2, 150_000)]
        [InlineData(LevelEnums.PrimarySchool, 5, 250_000)]
        [InlineData(LevelEnums.HighSchool, 1, 200_000)]
        public void ExactStudentCountUsesThatRate(LevelEnums level, int students, int expected) =>
            Assert.Equal((decimal)expected, Rates.For(level, students));

        [Fact]
        public void MoreStudentsThanTheLargestRateAreCappedAtTheLargest()
        {
            Assert.Equal(250_000m, Rates.For(LevelEnums.PrimarySchool, 6));
            Assert.Equal(250_000m, Rates.For(LevelEnums.PrimarySchool, 40));
            Assert.Equal(330_000.5m, Rates.For(LevelEnums.HighSchool, 9));
        }

        [Fact]
        public void AStudentCountWithoutItsOwnRateBelowTheMaximumPaysNothing()
        {
            // 3 and 4 students have no row for PrimarySchool and are below the largest count (5): no interpolation.
            Assert.Equal(0m, Rates.For(LevelEnums.PrimarySchool, 3));
            Assert.Equal(0m, Rates.For(LevelEnums.PrimarySchool, 4));
            Assert.Equal(0m, Rates.For(LevelEnums.HighSchool, 2));
        }

        [Fact]
        public void ALevelWithoutRatesPaysNothing()
        {
            Assert.Equal(0m, Rates.For(LevelEnums.SecondarySchool, 3));
            Assert.Equal(0m, new SessionRates(Array.Empty<SessionRate>()).For(LevelEnums.PrimarySchool, 1));
        }

        [Fact]
        public void LevelsAreIndependent() =>
            Assert.NotEqual(Rates.For(LevelEnums.PrimarySchool, 1), Rates.For(LevelEnums.HighSchool, 1));
    }
}
