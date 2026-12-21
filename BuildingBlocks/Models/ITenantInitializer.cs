namespace BuildingBlocks.Models;

/// <summary>
/// Gives a tenant what it needs before its first use of the business API (its own copy of the shared catalogs: KPI
/// criteria and scale, default tax contract type). Safe to call on every request: it does the work once per tenant.
/// </summary>
public interface ITenantInitializer
{
    Task EnsureAsync(string tenantId, CancellationToken cancellationToken = default);
}
