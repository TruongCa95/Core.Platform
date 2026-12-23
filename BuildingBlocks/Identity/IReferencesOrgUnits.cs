namespace BuildingBlocks.Identity
{
    /// <summary>
    /// A command that names units in its body (a class's unit, an assignment's unit). Units belong to the Auth
    /// service and are not database foreign keys, so the pipeline checks that each one is an active unit of the
    /// caller's tenant before the handler runs (HR extension, Phase 1).
    /// </summary>
    public interface IReferencesOrgUnits
    {
        /// <summary>The unit ids the command refers to; null and empty ids are ignored.</summary>
        IEnumerable<Guid?> ReferencedOrgUnitIds();
    }
}
