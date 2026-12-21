namespace BuildingBlocks.Identity
{
    /// <summary>
    /// A command that names users of the auth service (a teacher, a substitute) in its body. Those ids are not database
    /// foreign keys, so the pipeline checks that each one is a user of the caller's tenant before the handler runs.
    /// </summary>
    public interface IReferencesUsers
    {
        /// <summary>The user ids the command refers to; null and empty ids are ignored.</summary>
        IEnumerable<Guid?> ReferencedUserIds();
    }
}
