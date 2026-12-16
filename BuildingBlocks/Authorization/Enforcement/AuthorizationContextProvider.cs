using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// Delivers a user's context only under a tenant policy version the Auth service confirmed less than V ago (§4.2):
/// <list type="number">
/// <item>Version: reused while it was confirmed less than V ago (monotonic clock); otherwise fetched, with at most one
///   call in flight per tenant. A failed fetch denies: an older version is never reused, and there is no grace period.</item>
/// <item>Context: reused only when its version equals the confirmed version (and it is younger than the max age);
///   otherwise fetched from the Auth service.</item>
/// </list>
/// So once the Auth service is unreachable, every request of a tenant is denied no later than V after that tenant's
/// last successful version check. Both caches are size-limited. Singleton.
/// </summary>
public sealed class AuthorizationContextProvider
{
    private readonly IAuthorizationContextSource _source;
    private readonly TimeProvider _clock;
    private readonly IOptionsMonitor<PolicyEnforcementOptions> _options;
    private readonly ILogger<AuthorizationContextProvider> _logger;

    private readonly ConcurrentDictionary<string, VersionEntry> _versions = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Lazy<Task<long>>> _versionCalls = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<(string Tenant, Guid User), ContextEntry> _contexts = new();

    public AuthorizationContextProvider(
        IAuthorizationContextSource source,
        TimeProvider clock,
        IOptionsMonitor<PolicyEnforcementOptions> options,
        ILogger<AuthorizationContextProvider> logger)
    {
        _source = source;
        _clock = clock;
        _options = options;
        _logger = logger;
    }

    private sealed record VersionEntry(long Version, long CheckedAt);

    private sealed record ContextEntry(AuthorizationContextSnapshot Context, long FetchedAt);

    internal int CachedContextCount => _contexts.Count;

    internal int CachedTenantCount => _versions.Count;

    /// <summary>
    /// The caller's context under a version confirmed less than <paramref name="maxVersionAge"/> ago. Pass
    /// <see cref="TimeSpan.Zero"/> to confirm the version with the Auth service now (high-risk operations).
    /// </summary>
    /// <exception cref="AuthorizationUnavailableException">No confirmed version or no context: deny with 503.</exception>
    /// <exception cref="SubjectRejectedException">The Auth service refused the token: deny with 401.</exception>
    public async Task<AuthorizationContextSnapshot> GetAsync(
        string tenantId, Guid userId, string subjectToken, TimeSpan maxVersionAge, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tenantId) || userId == Guid.Empty || string.IsNullOrWhiteSpace(subjectToken))
            throw new SubjectRejectedException("The request has no usable subject.");

        var version = await GetConfirmedVersionAsync(tenantId, maxVersionAge, cancellationToken);

        var key = (tenantId, userId);
        if (_contexts.TryGetValue(key, out var cached)
            && cached.Context.Version == version
            && _clock.GetElapsedTime(cached.FetchedAt) < _options.CurrentValue.ContextMaxAge)
        {
            return cached.Context;
        }

        AuthorizationContextSnapshot context;
        try
        {
            context = await _source.GetContextAsync(subjectToken, cancellationToken);
        }
        catch (SubjectRejectedException)
        {
            _contexts.TryRemove(key, out _);
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogWarning("Authorization context for tenant {TenantId} unavailable: {Error}", tenantId, e.GetType().Name);
            throw new AuthorizationUnavailableException("The authorization context is unavailable.", e);
        }

        // The context must be about this caller, and never older than the version just confirmed.
        if (!string.Equals(context.TenantId, tenantId, StringComparison.Ordinal) || context.UserId != userId)
            throw new AuthorizationUnavailableException("The authorization context does not match the caller.");
        if (context.Version < version)
            throw new AuthorizationUnavailableException("The authorization context is older than the confirmed policy version.");
        if (context.Version > version) RecordVersion(tenantId, context.Version, _clock.GetTimestamp());

        _contexts[key] = new ContextEntry(context, _clock.GetTimestamp());
        TrimContexts();
        return context;
    }

    /// <summary>The tenant policy version confirmed less than <paramref name="maxAge"/> ago, fetching it if needed.</summary>
    public async Task<long> GetConfirmedVersionAsync(string tenantId, TimeSpan maxAge, CancellationToken cancellationToken)
    {
        if (maxAge > TimeSpan.Zero
            && _versions.TryGetValue(tenantId, out var entry)
            && _clock.GetElapsedTime(entry.CheckedAt) < maxAge)
        {
            return entry.Version;
        }

        if (maxAge <= TimeSpan.Zero)
        {
            // A forced check must start after the caller asked for it, so it never joins a call already in flight.
            return await FetchVersionAsync(tenantId);
        }

        var call = _versionCalls.GetOrAdd(tenantId, t => new Lazy<Task<long>>(() => FetchSharedVersionAsync(t)));
        return await call.Value.WaitAsync(cancellationToken);
    }

    private async Task<long> FetchSharedVersionAsync(string tenantId)
    {
        try
        {
            return await FetchVersionAsync(tenantId);
        }
        finally
        {
            _versionCalls.TryRemove(tenantId, out _);
        }
    }

    private async Task<long> FetchVersionAsync(string tenantId)
    {
        var startedAt = _clock.GetTimestamp();
        long fetched;
        try
        {
            // Not tied to one request: other requests of the tenant may be waiting for the same answer.
            fetched = await _source.GetTenantVersionAsync(tenantId, CancellationToken.None);
        }
        catch (Exception e)
        {
            _logger.LogWarning("Policy version of tenant {TenantId} could not be confirmed: {Error}", tenantId, e.GetType().Name);
            throw new AuthorizationUnavailableException("The tenant's policy version could not be confirmed.", e);
        }
        return RecordVersion(tenantId, fetched, startedAt);
    }

    /// <summary>
    /// Stores a confirmed version, checked at <paramref name="checkedAt"/> (when the call started, so the window is never
    /// longer than V). A version lower than one already seen is ignored and confirms nothing: versions only grow, so
    /// that answer is anomalous, and requests keep being denied until a consistent version is confirmed.
    /// </summary>
    private long RecordVersion(string tenantId, long version, long checkedAt)
    {
        var stored = _versions.AddOrUpdate(
            tenantId,
            _ => new VersionEntry(version, checkedAt),
            (_, existing) => version < existing.Version
                ? existing
                : new VersionEntry(version, Math.Max(existing.CheckedAt, checkedAt)));
        if (stored.Version > version)
        {
            _logger.LogWarning("Tenant {TenantId} reported policy version {Version}, lower than {Seen}; ignored.", tenantId, version, stored.Version);
            throw new AuthorizationUnavailableException("The tenant's policy version went backwards.");
        }
        TrimVersions();
        return stored.Version;
    }

    private void TrimContexts()
    {
        var limit = _options.CurrentValue.MaxCachedContexts;
        if (_contexts.Count <= limit) return;
        foreach (var stale in _contexts.OrderBy(e => e.Value.FetchedAt).Take(_contexts.Count - limit + limit / 10).ToList())
            _contexts.TryRemove(stale.Key, out _);
    }

    private void TrimVersions()
    {
        var limit = _options.CurrentValue.MaxCachedTenants;
        if (_versions.Count <= limit) return;
        foreach (var stale in _versions.OrderBy(e => e.Value.CheckedAt).Take(_versions.Count - limit + limit / 10).ToList())
            _versions.TryRemove(stale.Key, out _);
    }
}
