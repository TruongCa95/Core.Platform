namespace BuildingBlocks.Identity
{
    /// <summary>A user of the auth service, as far as the timesheet workflow needs to know.</summary>
    public sealed record DirectoryUser(Guid Id, string Username, string Email, string DisplayName);

    /// <summary>A role of the tenant; announcements can be addressed to the people holding it.</summary>
    public sealed record DirectoryRole(string Code, string Name);

    /// <summary>A unit of the tenant (HR extension, Phase 1). Classes, students and assignments reference it by id.</summary>
    public sealed record DirectoryOrgUnit(Guid Id, string Code, string Name, bool IsActive, Guid? ParentId = null, string TypeName = "", bool CanOwnData = false);

    /// <summary>
    /// Read-only view of the auth service's users, through its internal directory API (never its tables). Every call
    /// is limited to one tenant. When the auth service cannot answer, calls throw <see cref="UserDirectoryUnavailableException"/>.
    /// </summary>
    public interface IUserDirectory
    {
        /// <summary>A user of the tenant, also when disabled (not when deleted); null when there is none.</summary>
        Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default);

        /// <summary>Every enabled user of the tenant.</summary>
        Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default);

        /// <summary>The given users, limited to the tenant (ids of other tenants are ignored).</summary>
        Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Active users of the tenant who hold the permission together with its module's access, i.e. the people the
        /// permission matrix lets do it (the auth service's own rule, the one it authorizes with). With
        /// <paramref name="includeAdministrators"/>, also the holders of the ADMIN system role (who hold everything
        /// without explicit grants).
        /// </summary>
        Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default);

        /// <summary>Enabled users of the tenant that hold at least one of the given role codes (an announcement's chosen audience).</summary>
        Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default);

        /// <summary>
        /// Like <see cref="GetByPermissionAsync(string, string, bool, CancellationToken)"/>, also counting a permission held
        /// in <paramref name="orgUnitId"/> (e.g. who approves a KPI change of a class of that unit). The default (for
        /// doubles) ignores the unit.
        /// </summary>
        Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators,
            Guid? orgUnitId, CancellationToken cancellationToken = default) =>
            GetByPermissionAsync(tenantId, permission, includeAdministrators, cancellationToken);

        /// <summary>
        /// Enabled, unlocked users who hold at least one of the roles tenant-wide, or in <paramref name="orgUnitId"/> or one
        /// of its ancestor units (the auth service's tree rules; the ADMIN system role is never held in a unit). Used to
        /// find the holders of a role "in a unit" (approval levels). The default throws, so an implementation that does
        /// not know the unit can never fall back to every holder of the role in the tenant: callers fail closed (503).
        /// </summary>
        Task<IReadOnlyList<DirectoryUser>> GetByRolesInUnitAsync(string tenantId, IReadOnlyCollection<string> roleCodes, Guid orgUnitId,
            CancellationToken cancellationToken = default) =>
            throw new UserDirectoryUnavailableException("The user directory cannot list the holders of a role in a unit.");

        /// <summary>The tenant's units, inactive ones included (a class may still point to one). The default (for doubles) is none.</summary>
        Task<IReadOnlyList<DirectoryOrgUnit>> GetOrgUnitsAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryOrgUnit>>(Array.Empty<DirectoryOrgUnit>());
    }

    /// <summary>The auth service's directory could not be reached or answered wrongly: the request fails with 503.</summary>
    public sealed class UserDirectoryUnavailableException : Exception
    {
        public UserDirectoryUnavailableException(string message, Exception? inner = null) : base(message, inner) { }
    }
}
