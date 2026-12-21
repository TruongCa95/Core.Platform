using System.Collections.Concurrent;
using BuildingBlocks.Models;
using Infrastructure.Database.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Database
{
    /// <summary>
    /// Seeds a tenant's own KPI criteria, KPI scale and default tax contract type the first time the tenant uses the API.
    /// It runs in the request's own context, so everything is written for the signed-in tenant and an existing tenant
    /// (which already has these rows) is left untouched. Done once per tenant per process.
    /// <para>While a table still has rows nobody owns (the existing data, before the assign-to-tenant script has run), the
    /// defaults of that table are not created: they would duplicate the rows the script is about to give to the tenant.
    /// It is tried again on the next request.</para>
    /// </summary>
    public sealed class TenantInitializer : ITenantInitializer
    {
        private static readonly ConcurrentDictionary<string, bool> Done = new(StringComparer.Ordinal);
        private static readonly SemaphoreSlim Gate = new(1, 1);

        private readonly MySqlDBContext _db;
        private readonly ILogger<TenantInitializer> _logger;

        public TenantInitializer(MySqlDBContext db, ILogger<TenantInitializer> logger)
        {
            _db = db;
            _logger = logger;
        }

        /// <summary>
        /// True: the tenant has none of the rows and nobody else's unassigned rows exist, so create the defaults.
        /// False: unassigned rows exist, so wait for them to be assigned. Null: the tenant already has rows.
        /// </summary>
        private async Task<bool?> NeedsDefaults<T>(DbSet<T> set, CancellationToken cancellationToken) where T : Domain.Entities.BaseEntity
        {
            if (await set.AnyAsync(cancellationToken)) return null;
            return !await set.IgnoreQueryFilters().AnyAsync(e => e.TenantId == string.Empty, cancellationToken);
        }

        public async Task EnsureAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(tenantId) || Done.ContainsKey(tenantId)) return;
            if (!string.Equals(_db.CurrentTenantId, tenantId, StringComparison.Ordinal)) return;

            await Gate.WaitAsync(cancellationToken);
            try
            {
                if (Done.ContainsKey(tenantId)) return;

                var added = 0;
                var waitingForAssignment = false;
                if (await NeedsDefaults(_db.KPICriterias, cancellationToken) is { } criteria) { if (criteria) { _db.KPICriterias.AddRange(TenantDefaults.KpiCriteria()); added++; } else waitingForAssignment = true; }
                if (await NeedsDefaults(_db.KPIScales, cancellationToken) is { } scales) { if (scales) { _db.KPIScales.AddRange(TenantDefaults.KpiScales()); added++; } else waitingForAssignment = true; }
                if (await NeedsDefaults(_db.TaxContractTypes, cancellationToken) is { } tax)
                {
                    if (tax)
                    {
                        var (type, rule) = TenantDefaults.DefaultTax();
                        _db.TaxContractTypes.Add(type);
                        _db.TaxRules.Add(rule);
                        added++;
                    }
                    else waitingForAssignment = true;
                }

                if (added > 0)
                {
                    await _db.SaveChangesAsync(cancellationToken);
                    _logger.LogInformation("Tenant {TenantId} started with its default catalogs ({Count} sets).", tenantId, added);
                }
                if (!waitingForAssignment) Done[tenantId] = true;
            }
            finally
            {
                Gate.Release();
            }
        }
    }
}
