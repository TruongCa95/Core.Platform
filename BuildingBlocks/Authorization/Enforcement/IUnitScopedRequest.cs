namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// A command or query whose data belongs to units (HR extension, Phase 1). Before the handler runs,
/// <c>UnitScopeBehavior</c> sets <see cref="Scope"/> to where the caller may use <see cref="ScopePermission"/>; the
/// handler keeps only rows of that scope (reads) and refuses changes outside it (writes). Whatever a client sends for
/// <see cref="Scope"/> is overwritten. A request that is not unit-scoped is refused (403) when the caller reached the
/// endpoint only through a role held in a unit, so a handler that does not know about units can never show
/// another unit's data.
/// </summary>
public interface IUnitScopedRequest
{
    /// <summary>The permission whose scope applies (usually the endpoint's own).</summary>
    string ScopePermission { get; }

    /// <summary>Set by the pipeline; <see cref="UnitScope.None"/> until then (fail closed).</summary>
    UnitScope Scope { get; set; }
}
