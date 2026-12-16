using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuildingBlocks.Authorization.Enforcement;

public static class PolicyEnforcementServiceCollectionExtensions
{
    /// <summary>Registers a module's catalog (called from each module's Add&lt;Module&gt;Module).</summary>
    public static IServiceCollection AddAuthorizationCatalog<TContributor>(this IServiceCollection services)
        where TContributor : class, IAuthorizationCatalogContributor, new()
    {
        services.AddSingleton<IAuthorizationCatalogContributor>(new TContributor());
        return services;
    }

    /// <summary>
    /// Phase 2 enforcement: the catalog, the context provider and its caches, the policy handler, the result handler
    /// (503/401), the controller convention and the high-risk filter. Throws when the configuration would not fail
    /// closed (see <see cref="PolicyEnforcementOptions.Validate"/>).
    /// </summary>
    public static IServiceCollection AddPolicyEnforcement(this IServiceCollection services, IConfiguration configuration, string? defaultServiceBaseUrl)
    {
        var section = configuration.GetSection(PolicyEnforcementOptions.SectionName);
        var options = section.Get<PolicyEnforcementOptions>() ?? new PolicyEnforcementOptions();
        options.ServiceBaseUrl ??= defaultServiceBaseUrl;
        var errors = options.Validate();
        if (errors.Count > 0) throw new InvalidOperationException(string.Join(" ", errors));

        services.AddOptions<PolicyEnforcementOptions>()
            .Bind(section)
            .PostConfigure(o => o.ServiceBaseUrl ??= defaultServiceBaseUrl);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(sp => new AuthorizationCatalog(sp.GetServices<IAuthorizationCatalogContributor>()));
        services.TryAddSingleton<IAuthorizationContextSource, AuthServiceContextSource>();
        services.TryAddSingleton<ServiceTokenProvider>();
        services.TryAddSingleton<AuthorizationContextProvider>();
        services.TryAddScoped<IRequestAuthorization, RequestAuthorization>();
        services.TryAddScoped<IPermissionService, PermissionService>();
        // The second check of high-risk operations, run by the unit of work right before it saves.
        services.AddHttpContextAccessor();
        services.TryAddScoped<HighRiskCommitCheck>();
        services.AddScoped<BuildingBlocks.Persistence.ICommitCheck>(sp => sp.GetRequiredService<HighRiskCommitCheck>());

        services.AddHttpClient(AuthServiceContextSource.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(2))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                ConnectTimeout = TimeSpan.FromSeconds(1),
                AllowAutoRedirect = false
            });

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PolicyEnforcementHandler>();
        services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, PolicyEnforcementResultHandler>();
        services.AddOptions<MvcOptions>().Configure<AuthorizationCatalog>((mvc, catalog) =>
        {
            var errors = catalog.Validate();
            if (errors.Count > 0) throw new InvalidOperationException("The authorization catalog is invalid:\n" + string.Join("\n", errors));
            mvc.Conventions.Add(new ModuleAccessConvention(catalog));
        });
        return services;
    }
}
