using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// Marks a controller that needs only the baseline (an authenticated caller of an allowed tenant): host endpoints such
/// as /api/authorization/me, and module endpoints that act only on the caller's own data (their own notifications).
/// Such a controller carries no [HasPermission]. The architecture tests list every such endpoint, so adding one is a
/// reviewed change.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AuthenticatedEndpointAttribute : Attribute
{
}

/// <summary>
/// Applied to every controller at startup, so no endpoint can be added without its checks:
/// <list type="bullet">
/// <item>A controller in a module's assembly gets that module's access requirement ("module:CODE").</item>
/// <item>Each of its actions must carry exactly one [HasPermission] naming an action permission of the same module.</item>
/// <item>An action whose permission is high-risk gets the check-before / check-again-before-commit filter.</item>
/// <item>A controller outside every module must be marked [AuthenticatedEndpoint].</item>
/// <item>A module controller marked [AuthenticatedEndpoint] (own data only) gets the baseline only and must carry no
///   [HasPermission].</item>
/// </list>
/// Any violation stops the application from starting.
/// </summary>
public sealed class ModuleAccessConvention : IApplicationModelConvention
{
    private readonly AuthorizationCatalog _catalog;

    public ModuleAccessConvention(AuthorizationCatalog catalog) => _catalog = catalog;

    public void Apply(ApplicationModel application)
    {
        var errors = new List<string>();
        foreach (var controller in application.Controllers)
        {
            var name = controller.ControllerType.Name;
            var contributor = _catalog.ContributorFor(controller.ControllerType.Assembly);
            if (contributor == null)
            {
                if (!controller.Attributes.OfType<AuthenticatedEndpointAttribute>().Any())
                    errors.Add($"{name} is in no module and is not marked [AuthenticatedEndpoint].");
                continue;
            }

            var module = contributor.Module;
            if (controller.Attributes.OfType<AuthenticatedEndpointAttribute>().Any())
            {
                // Own data only: the baseline policy applies; a permission here would suggest a check that is not made.
                foreach (var action in controller.Actions)
                {
                    var label = $"{name}.{action.ActionMethod.Name}";
                    if (action.Attributes.OfType<IAllowAnonymous>().Any() || controller.Attributes.OfType<IAllowAnonymous>().Any())
                        errors.Add($"{label} allows anonymous access inside module {module.Code}.");
                    if (action.Attributes.OfType<HasPermissionAttribute>().Any() || controller.Attributes.OfType<HasPermissionAttribute>().Any())
                        errors.Add($"{label} is an [AuthenticatedEndpoint] and must not carry [HasPermission].");
                }
                continue;
            }

            foreach (var selector in controller.Selectors)
                selector.EndpointMetadata.Add(new AuthorizeAttribute(ModuleAccessRequirement.PolicyPrefix + module.Code));
            if (controller.Selectors.Count == 0)
                errors.Add($"{name} has no route, so module access cannot be attached.");

            foreach (var action in controller.Actions)
            {
                var label = $"{name}.{action.ActionMethod.Name}";
                if (action.Attributes.OfType<IAllowAnonymous>().Any() || controller.Attributes.OfType<IAllowAnonymous>().Any())
                {
                    errors.Add($"{label} allows anonymous access inside module {module.Code}.");
                    continue;
                }

                var permissions = action.Attributes.OfType<HasPermissionAttribute>().Select(a => a.Policy)
                    .Concat(controller.Attributes.OfType<HasPermissionAttribute>().Select(a => a.Policy)).ToList();
                if (permissions.Count != 1)
                {
                    errors.Add($"{label} must have exactly one [HasPermission], has {permissions.Count}.");
                    continue;
                }

                var definition = _catalog.FindPermission(permissions[0]!);
                if (definition == null || definition.ModuleCode != module.Code || definition.Kind != PermissionKind.Action)
                {
                    errors.Add($"{label}: {permissions[0]} is not an action permission of module {module.Code}.");
                    continue;
                }

                if (definition.IsHighRisk) action.Filters.Add(new HighRiskOperationFilterFactory(definition.Code));
            }
        }

        if (errors.Count > 0)
            throw new InvalidOperationException("Authorization conventions violated:\n" + string.Join("\n", errors));
    }
}
