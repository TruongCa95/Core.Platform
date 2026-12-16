using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TimeSheetManagement.Tests.Schema;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// D8 / §4.4 against a real MySQL database: a high-risk write is saved only if it is still allowed under a version
/// confirmed just before the unit of work saves; when the permission is revoked in between, nothing of it is saved.
/// </summary>
[Collection(PhaseSCollection.Name)]
public sealed class HighRiskRollbackTests
{
    private const string Tenant = SecuredApiFactory.AllowedTenant;

    private static async Task<HttpStatusCode> LockMonth(PolicyApiFactory factory, Guid user, int month)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/TimesheetClosing/period")
        {
            Content = new StringContent($"{{\"year\":2031,\"month\":{month},\"lockAt\":\"2031-0{month}-28T00:00:00Z\",\"notify\":false}}",
                Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PolicyTokens.For(user));
        return (await factory.CreateClient().SendAsync(request)).StatusCode;
    }

    [SkippableFact]
    public async Task ARevocationBeforeCommitRollsTheWholeWriteBack()
    {
        await using var db = await MySqlTestDatabase.CreateAsync();
        await using (var context = db.CreateContext())
        {
            await context.Database.MigrateAsync();
        }

        using var factory = new PolicyApiFactory(db.ConnectionString);
        var admin = Guid.NewGuid();

        // Allowed throughout: committed, and the log names the version the commit relied on.
        factory.Source.Grant(Tenant, admin, "TIMESHEET.ACCESS", "TIMESHEET.PERIOD_LOCK");
        Assert.Equal(HttpStatusCode.OK, await LockMonth(factory, admin, 3));
        Assert.Equal(1, await db.ScalarAsync("SELECT COUNT(*) FROM TimesheetPeriods WHERE Year = 2031 AND Month = 3"));
        Assert.Contains(factory.LogMessages, m => m.Contains("High-risk TIMESHEET.PERIOD_LOCK committed") && m.Contains($"version {factory.Source.Version(Tenant)}"));
        var callsPerRequest = factory.Source.VersionCalls;
        Assert.True(callsPerRequest >= 2, "the operation confirms the version before it starts and again before commit");

        // Revoked between the first check and commit: the last version call of the request is the check before commit.
        factory.Source.Reset();
        factory.Source.Grant(Tenant, admin, "TIMESHEET.ACCESS", "TIMESHEET.PERIOD_LOCK");
        factory.Source.OnVersionCall = call =>
        {
            if (call == callsPerRequest) factory.Source.Grant(Tenant, admin, "TIMESHEET.ACCESS");
        };

        Assert.Equal(HttpStatusCode.Forbidden, await LockMonth(factory, admin, 4));
        Assert.Equal(0, await db.ScalarAsync("SELECT COUNT(*) FROM TimesheetPeriods WHERE Year = 2031 AND Month = 4"));
        Assert.Contains(factory.LogMessages, m => m.Contains("High-risk TIMESHEET.PERIOD_LOCK rolled back"));

        // Revoked after the endpoint's policy check but before the operation starts: refused, nothing written.
        factory.Source.Reset();
        factory.Source.Grant(Tenant, admin, "TIMESHEET.ACCESS", "TIMESHEET.PERIOD_LOCK");
        factory.Source.OnVersionCall = call =>
        {
            if (call == 2) factory.Source.Grant(Tenant, admin, "TIMESHEET.ACCESS");
        };
        Assert.Equal(HttpStatusCode.Forbidden, await LockMonth(factory, admin, 6));
        Assert.Equal(2, factory.Source.VersionCalls); // the policy check, then the operation's own confirmation
        Assert.Equal(0, await db.ScalarAsync("SELECT COUNT(*) FROM TimesheetPeriods WHERE Year = 2031 AND Month = 6"));

        // The Auth service becomes unreachable just before commit: also rolled back (503), never committed.
        factory.Source.Reset();
        factory.Source.Grant(Tenant, admin, "TIMESHEET.ACCESS", "TIMESHEET.PERIOD_LOCK");
        factory.Source.OnVersionCall = call =>
        {
            if (call == callsPerRequest) factory.Source.Unreachable = true;
        };
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await LockMonth(factory, admin, 5));
        Assert.Equal(0, await db.ScalarAsync("SELECT COUNT(*) FROM TimesheetPeriods WHERE Year = 2031 AND Month = 5"));
    }
}
