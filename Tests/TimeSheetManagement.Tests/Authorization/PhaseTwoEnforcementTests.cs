using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// Phase 2 through the real pipeline (authentication, policies, filters) with enforcement on and a fake Auth
/// service: module access AND action permission, from the versioned context only.
/// </summary>
[Collection(PhaseSCollection.Name)]
public sealed class PhaseTwoEnforcementTests : IClassFixture<PolicyApiFactory>
{
    private const string Tenant = SecuredApiFactory.AllowedTenant;
    private const string Timesheets = "/api/TimeSheets?month=1&year=2026";

    private readonly PolicyApiFactory _factory;

    public PhaseTwoEnforcementTests(PolicyApiFactory factory)
    {
        _factory = factory;
        _factory.Source.Reset();
    }

    private async Task<HttpResponseMessage> GetAsync(string path, Guid user, IDictionary<string, object>? claims = null)
    {
        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PolicyTokens.For(user, extraClaims: claims));
        return await client.SendAsync(request);
    }

    /// <summary>Passed authorization: whatever happens next (the test database is unreachable) is not 401/403/503.</summary>
    private static void AssertAuthorized(HttpResponseMessage response) =>
        Assert.DoesNotContain(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.ServiceUnavailable });

    [Fact]
    public async Task ModuleAccessAndTheActionAreBothRequired()
    {
        var both = Guid.NewGuid();
        var actionOnly = Guid.NewGuid();
        var accessOnly = Guid.NewGuid();
        var nothing = Guid.NewGuid();
        _factory.Source.Grant(Tenant, both, "TIMESHEET.ACCESS", "TIMESHEET.VIEW");
        _factory.Source.Grant(Tenant, actionOnly, "TIMESHEET.VIEW");
        _factory.Source.Grant(Tenant, accessOnly, "TIMESHEET.ACCESS");

        AssertAuthorized(await GetAsync(Timesheets, both));
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(Timesheets, actionOnly)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(Timesheets, accessOnly)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(Timesheets, nothing)).StatusCode);
    }

    [Fact]
    public async Task AccessToOneModuleOpensNoOther()
    {
        var user = Guid.NewGuid();
        _factory.Source.Grant(Tenant, user, "TIMESHEET.ACCESS", "TIMESHEET.VIEW", "PAYROLL.SALARY_RATE_VIEW");
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/TimeSheets/Salaries", user)).StatusCode);
    }

    [Fact]
    public async Task ForgedPermissionAndRoleClaimsHaveNoEffect()
    {
        var user = Guid.NewGuid();
        var forged = new Dictionary<string, object>
        {
            ["permissions"] = new[] { "TIMESHEET.ACCESS", "TIMESHEET.VIEW", "timesheet:read" },
            ["role"] = "ADMIN",
            ["roles"] = new[] { "ADMIN", "SYSTEM_ADMIN" }
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(Timesheets, user, forged)).StatusCode);
    }

    [Fact]
    public async Task NoContextMeans503AndAnInactiveUserMeans401()
    {
        var user = Guid.NewGuid();
        _factory.Source.Grant(Tenant, user, "TIMESHEET.ACCESS", "TIMESHEET.VIEW");

        _factory.Source.Unreachable = true;
        var unavailable = await GetAsync(Timesheets, user);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        Assert.True(unavailable.Headers.Contains("Retry-After"));
        _factory.Source.Unreachable = false;

        _factory.Source.Deactivate(Tenant, user);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(Timesheets, user)).StatusCode);

        var other = Guid.NewGuid();
        _factory.Source.RejectSubject = true;
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(Timesheets, other)).StatusCode);
    }

    [Fact]
    public async Task ADenialSaysNothingAboutWhichPermissionWasMissing()
    {
        var response = await GetAsync(Timesheets, Guid.NewGuid());
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("TIMESHEET", body);
    }

    [Fact]
    public async Task MeListsOnlyWhatTheContextGrantsAndTheAppImplements()
    {
        var user = Guid.NewGuid();
        _factory.Source.Grant(Tenant, user, "TIMESHEET.ACCESS", "TIMESHEET.VIEW", "PAYROLL.KPI_VIEW", "NOT.IMPLEMENTED", "timesheet:read");
        var response = await GetAsync("/api/authorization/me", user);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var permissions = json.RootElement.GetProperty("permissions").EnumerateArray().Select(e => e.GetString()).ToArray();
        // PAYROLL.KPI_VIEW without PAYROLL.ACCESS opens nothing, so it is not offered.
        Assert.Equal(new[] { "TIMESHEET.ACCESS", "TIMESHEET.VIEW" }, permissions);
        Assert.Equal(_factory.Source.Version(Tenant), json.RootElement.GetProperty("policyVersion").GetInt64());
    }

    [Fact]
    public void EveryModuleEndpointRequiresItsModuleAndExactlyOneActionOfThatModule()
    {
        var catalog = _factory.Services.GetRequiredService<AuthorizationCatalog>();
        var failures = new List<string>();
        foreach (var (endpoint, action) in Endpoints())
        {
            var name = $"{action.ControllerTypeInfo.Name}.{action.MethodInfo.Name}";
            var policies = endpoint.Metadata.OfType<IAuthorizeData>().Select(a => a.Policy).Where(p => p != null).ToList();
            var contributor = catalog.ContributorFor(action.ControllerTypeInfo.Assembly);
            var ownDataOnly = action.ControllerTypeInfo.GetCustomAttribute<AuthenticatedEndpointAttribute>() != null;
            if (contributor == null)
            {
                if (!ownDataOnly)
                    failures.Add($"{name}: outside every module and not an approved authenticated endpoint.");
                continue;
            }
            if (ownDataOnly)
            {
                // A module endpoint on the caller's own data: baseline only, no module or action requirement.
                if (policies.Any(p => p!.StartsWith(ModuleAccessRequirement.PolicyPrefix) || catalog.FindPermission(p!) != null))
                    failures.Add($"{name}: an own-data endpoint carries a permission requirement.");
                continue;
            }
            var modules = policies.Where(p => p!.StartsWith(ModuleAccessRequirement.PolicyPrefix)).ToList();
            var actions = policies.Where(p => catalog.FindPermission(p!) is { Kind: PermissionKind.Action }).ToList();
            if (modules.Count != 1 || modules[0] != ModuleAccessRequirement.PolicyPrefix + contributor.Module.Code)
                failures.Add($"{name}: module requirement {string.Join(",", modules)}.");
            if (actions.Count != 1 || catalog.FindPermission(actions[0]!)!.ModuleCode != contributor.Module.Code)
                failures.Add($"{name}: action requirement {string.Join(",", actions)}.");
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void OnlyTheApprovedEndpointsNeedNoPermission()
    {
        var outside = Endpoints()
            .Where(e => e.Action.ControllerTypeInfo.GetCustomAttribute<AuthenticatedEndpointAttribute>() != null)
            .Select(e => $"{e.Action.ControllerTypeInfo.Name}.{e.Action.MethodInfo.Name}")
            .ToList();
        // Every addition here is a reviewed decision: these need only a signed-in user of an allowed tenant.
        Assert.Equal(
            new[] { "AuthorizationController.GetMe", "NotificationsController.GetMine", "NotificationsController.MarkAllRead", "NotificationsController.MarkRead" },
            outside.OrderBy(n => n, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void EveryHighRiskEndpointChecksAgainBeforeCommit()
    {
        var catalog = _factory.Services.GetRequiredService<AuthorizationCatalog>();
        var failures = new List<string>();
        foreach (var (_, action) in Endpoints())
        {
            var permission = action.MethodInfo.GetCustomAttribute<HasPermissionAttribute>()?.Policy;
            var highRisk = permission != null && catalog.FindPermission(permission)?.IsHighRisk == true;
            var filtered = action.FilterDescriptors.Any(f => f.Filter is HighRiskOperationFilterFactory h && h.Permission == permission);
            if (highRisk != filtered) failures.Add($"{action.ControllerTypeInfo.Name}.{action.MethodInfo.Name}: high-risk {highRisk}, filter {filtered}.");
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
        // D8: month lock/finalize/reopen, salary, KPI, tax, payroll payment and revenue changes.
        Assert.Equal(
            new[] { "APPROVAL.DEFINITION_PUBLISH", "APPROVAL.PROCESS_ENABLE", "APPROVAL.TASK_ACT", "APPROVAL.TASK_MANAGE", "PAYROLL.KPI_APPROVE", "PAYROLL.KPI_CONFIG_MANAGE", "PAYROLL.KPI_MANAGE", "PAYROLL.PAYMENT_APPROVE", "PAYROLL.PAYMENT_MARK_PAID", "PAYROLL.REVENUE_MANAGE", "PAYROLL.SALARY_RATE_MANAGE", "PAYROLL.TAX_MANAGE", "PAYROLL.TAX_PROFILE_MANAGE", "TIMESHEET.FINALIZE", "TIMESHEET.PERIOD_LOCK", "TIMESHEET.REOPEN" },
            catalog.Permissions.Where(p => p.IsHighRisk).Select(p => p.Code).OrderBy(c => c, StringComparer.Ordinal).ToArray());
    }

    private IEnumerable<(Microsoft.AspNetCore.Http.Endpoint Endpoint, ControllerActionDescriptor Action)> Endpoints() =>
        _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Select(e => (e, e.Metadata.GetMetadata<ControllerActionDescriptor>()))
            .Where(x => x.Item2 != null)
            .Select(x => (x.e, x.Item2!));
}

/// <summary>Configuration rules: permissions are always enforced, so a missing service client stops the API.</summary>
[Collection(PhaseSCollection.Name)]
public sealed class PhaseTwoConfigurationTests
{
    [Fact]
    public void WithoutAServiceClientSecretTheApiRefusesToStart()
    {
        using var factory = new MisconfiguredFactory();
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("ClientSecret", Flatten(error));
    }

    private static string Flatten(Exception error)
    {
        var messages = new List<string>();
        for (var e = error; e != null; e = e.InnerException) messages.Add(e.Message);
        return string.Join(" | ", messages);
    }

    private sealed class MisconfiguredFactory : SecuredApiFactory
    {
        public MisconfiguredFactory() : base("Testing", new[] { AllowedTenant }) { }

        protected override void ConfigureMore(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
            builder.UseSetting("Authorization:ClientSecret", "");
    }
}
