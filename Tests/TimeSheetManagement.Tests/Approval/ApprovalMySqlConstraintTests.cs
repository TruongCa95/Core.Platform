using Microsoft.EntityFrameworkCore;
using TimeSheetManagement.Tests.Schema;
using Xunit;

namespace TimeSheetManagement.Tests.Approval;

/// <summary>
/// What keeps two approvers (or a double click) from both winning is a database constraint, not application code. Needs MySQL
/// (TEST_MYSQL_CONNECTION or Docker); skipped otherwise.
/// </summary>
public class ApprovalMySqlConstraintTests
{
    [SkippableFact]
    public async Task TheMigrationCreatesTheUniqueKeysThatMakeActionsSingleWinner()
    {
        await using var db = await MySqlTestDatabase.CreateAsync();
        await using (var context = db.CreateContext())
        {
            await context.Database.MigrateAsync();
        }

        Assert.Equal(1, await db.ScalarAsync("SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ApprovalInstances' AND NON_UNIQUE = 0 AND COLUMN_NAME = 'ActiveKey'"));
        Assert.Equal(1, await db.ScalarAsync("SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ApprovalActions' AND NON_UNIQUE = 0 AND COLUMN_NAME = 'IdempotencyKey'"));
        Assert.Equal(1, await db.ScalarAsync("SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ApprovalTaskCandidates' AND NON_UNIQUE = 0 AND COLUMN_NAME = 'AddedAt'"));
    }
}
