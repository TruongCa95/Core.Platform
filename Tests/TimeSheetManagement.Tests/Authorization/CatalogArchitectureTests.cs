using System.Reflection;
using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>The code-defined catalog is valid, and every endpoint names exactly one permission of its own module.</summary>
[Collection(PhaseSCollection.Name)]
public sealed class CatalogArchitectureTests : IClassFixture<SecuredApiFactory>
{
    private static readonly string[] ExpectedModules = { "APPROVAL", "AUDIT", "CLASSROOM", "NOTIFICATION", "ORGANIZATION", "PAYROLL", "STUDENT", "TIMESHEET", "WORK_SCHEDULE" };

    private readonly SecuredApiFactory _factory;

    public CatalogArchitectureTests(SecuredApiFactory factory) => _factory = factory;

    [Fact]
    public void CatalogIsValid()
    {
        var catalog = Catalog();
        Assert.Equal(ExpectedModules, catalog.Modules.Select(m => m.Code).ToArray());
        Assert.Empty(catalog.Validate());
    }

    [Fact]
    public void ACatalogIsBuiltFromItsPermissionConstants()
    {
        var timesheet = new Modules.Timesheet.Authorization.TimesheetAuthorizationCatalog();
        Assert.Equal(16, timesheet.Permissions.Count);
        Assert.Single(timesheet.Permissions, p => p.Kind == PermissionKind.Access && p.Code == "TIMESHEET.ACCESS");
        Assert.Equal(
            new[] { "TIMESHEET.FINALIZE", "TIMESHEET.PERIOD_LOCK", "TIMESHEET.REOPEN" },
            timesheet.Permissions.Where(p => p.IsHighRisk).Select(p => p.Code).OrderBy(c => c, StringComparer.Ordinal));
        Assert.All(timesheet.Permissions, p => Assert.Equal("TIMESHEET", p.ModuleCode));
    }

    [Fact]
    public void EveryModuleEndpointHasExactlyOnePermissionOfItsModule()
    {
        var catalog = Catalog();
        var failures = new List<string>();
        foreach (var action in Actions())
        {
            var name = $"{action.ControllerTypeInfo.Name}.{action.MethodInfo.Name}";
            var contributor = catalog.ContributorFor(action.ControllerTypeInfo.Assembly);
            if (contributor == null)
            {
                if (action.ControllerTypeInfo.GetCustomAttribute<AuthenticatedEndpointAttribute>() == null)
                    failures.Add($"{name}: its assembly has no catalog and it is not an approved authenticated endpoint.");
                continue;
            }
            // Own-data endpoints of a module (the inbox) need the baseline only; PhaseTwoEnforcementTests lists them.
            if (action.ControllerTypeInfo.GetCustomAttribute<AuthenticatedEndpointAttribute>() != null)
            {
                if (action.MethodInfo.GetCustomAttributes<HasPermissionAttribute>(true).Any())
                    failures.Add($"{name}: an own-data endpoint carries [HasPermission].");
                continue;
            }
            var permissions = action.MethodInfo.GetCustomAttributes<HasPermissionAttribute>(true)
                .Concat(action.ControllerTypeInfo.GetCustomAttributes<HasPermissionAttribute>(true))
                .Select(a => a.Policy).ToList();
            if (permissions.Count != 1)
            {
                failures.Add($"{name}: {permissions.Count} [HasPermission] attributes.");
                continue;
            }
            var definition = catalog.FindPermission(permissions[0]!);
            if (definition is not { Kind: PermissionKind.Action } || definition.ModuleCode != contributor.Module.Code)
                failures.Add($"{name}: {permissions[0]} is not an action of module {contributor.Module.Code}.");
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void EveryActionPermissionIsUsedByAnEndpoint()
    {
        var used = Actions().SelectMany(a => a.MethodInfo.GetCustomAttributes<HasPermissionAttribute>(true)).Select(a => a.Policy).ToHashSet();
        // Permissions checked inside services rather than on an endpoint of their own.
        var serviceLevel = new[] { "TIMESHEET.LOCKED_EDIT", "TIMESHEET.VIEW_ALL", "WORK_SCHEDULE.EDIT_PAST" };
        var unused = Catalog().Permissions
            .Where(p => p.Kind == PermissionKind.Action && !used.Contains(p.Code) && !serviceLevel.Contains(p.Code))
            .Select(p => p.Code).ToList();
        Assert.Empty(unused);
    }

    [Fact]
    public void GenericFrameworkDependsOnNoModuleOrEntity()
    {
        var references = typeof(AuthorizationCatalog).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
        Assert.DoesNotContain("Domain", references);
        Assert.DoesNotContain(references, name => name != null && Contributors().Any(c => c.GetType().Assembly.GetName().Name == name));
    }

    [Fact]
    public void ValidatorRejectsBrokenCatalogs()
    {
        var errors = new AuthorizationCatalog(new[] { new BrokenCatalog() }).Validate();

        Assert.Contains(errors, e => e.Contains("exactly one access permission"));
        Assert.Contains(errors, e => e.Contains("BROKEN.view") && e.Contains("not <MODULE>.<ACTION>"));
        Assert.Contains(errors, e => e.Contains("BROKEN.EDIT is defined more than once"));
        Assert.Contains(errors, e => e.Contains("OTHER.THING must belong to module BROKEN"));
        Assert.Contains(errors, e => e.Contains("BROKEN.EMPTY has no description"));
    }

    // ------------------------------------------------------------------ helpers

    private IEnumerable<ControllerActionDescriptor> Actions() =>
        _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Select(e => e.Metadata.GetMetadata<ControllerActionDescriptor>())
            .OfType<ControllerActionDescriptor>();

    private IEnumerable<IAuthorizationCatalogContributor> Contributors() =>
        _factory.Services.GetServices<IAuthorizationCatalogContributor>();

    private AuthorizationCatalog Catalog() => _factory.Services.GetRequiredService<AuthorizationCatalog>();

    private sealed class BrokenCatalog : IAuthorizationCatalogContributor
    {
        public ModuleDefinition Module { get; } = new("BROKEN", "Broken");
        public IReadOnlyList<PermissionDefinition> Permissions { get; } = new PermissionDefinition[]
        {
            new("BROKEN.view", "BROKEN", PermissionKind.Action, "Lower case."),
            new("BROKEN.EDIT", "BROKEN", PermissionKind.Action, "Edit."),
            new("BROKEN.EDIT", "BROKEN", PermissionKind.Action, "Duplicate."),
            new("OTHER.THING", "BROKEN", PermissionKind.Action, "Wrong module."),
            new("BROKEN.EMPTY", "BROKEN", PermissionKind.Action, " "),
            new("BROKEN.OPEN", "BROKEN", PermissionKind.Access, "Wrong access code."),
        };
    }
}
