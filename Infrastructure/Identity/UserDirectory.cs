using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Identity;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Identity
{
    /// <summary>
    /// Reads users straight from the auth service's tables (it shares this database), so the Core API does not
    /// need an extra service call just to resolve a user id or find recipients for a notification.
    /// </summary>
    public sealed class UserDirectory : IUserDirectory
    {
        private readonly MySqlDBContext _context;

        public UserDirectory(MySqlDBContext context) => _context = context;

        // Plain result type for raw SQL; property names match the selected column aliases.
        private sealed class UserRow
        {
            public Guid Id { get; set; }
            public string Username { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
        }

        private sealed class RoleRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
        }

        private const string Columns = "u.Id AS Id, u.Username AS Username, u.Email AS Email, u.FirstName AS FirstName, u.LastName AS LastName";

        public async Task<DirectoryUser?> FindByUsernameAsync(string tenantId, string username, CancellationToken cancellationToken = default)
        {
            var rows = await _context.Database
                .SqlQueryRaw<UserRow>($"SELECT {Columns} FROM users u WHERE u.TenantId = {{0}} AND u.Username = {{1}} AND u.IsDeleted = 0 LIMIT 1", tenantId, username)
                .ToListAsync(cancellationToken);
            return rows.Select(ToUser).FirstOrDefault();
        }

        public async Task<DirectoryUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var rows = await _context.Database
                .SqlQueryRaw<UserRow>($"SELECT {Columns} FROM users u WHERE u.Id = {{0}} AND u.IsDeleted = 0 LIMIT 1", id.ToString())
                .ToListAsync(cancellationToken);
            return rows.Select(ToUser).FirstOrDefault();
        }

        public async Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            var rows = await _context.Database
                .SqlQueryRaw<UserRow>($"SELECT {Columns} FROM users u WHERE u.TenantId = {{0}} AND u.IsDeleted = 0 AND u.IsEnabled = 1 ORDER BY u.Username", tenantId)
                .ToListAsync(cancellationToken);
            return rows.Select(ToUser).ToList();
        }

        public async Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0) return Array.Empty<DirectoryUser>();

            var placeholders = string.Join(", ", ids.Select((_, i) => $"{{{i + 1}}}"));
            var parameters = new object[] { tenantId }.Concat(ids.Select(i => (object)i.ToString())).ToArray();
            var rows = await _context.Database
                .SqlQueryRaw<UserRow>($"SELECT {Columns} FROM users u WHERE u.TenantId = {{0}} AND u.IsDeleted = 0 AND u.IsEnabled = 1 AND u.Id IN ({placeholders})", parameters)
                .ToListAsync(cancellationToken);
            return rows.Select(ToUser).ToList();
        }

        public async Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            var rows = await _context.Database
                .SqlQueryRaw<RoleRow>("SELECT r.Code AS Code, r.Name AS Name FROM roles r WHERE r.TenantId = {0} AND r.IsDeleted = 0 ORDER BY r.Name", tenantId)
                .ToListAsync(cancellationToken);
            return rows.Select(r => new DirectoryRole(r.Code, r.Name)).ToList();
        }

        public async Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default)
        {
            if (roleCodes.Count == 0) return Array.Empty<DirectoryUser>();

            // Role codes become positional parameters ({1}, {2}, ...); {0} is the tenant.
            var placeholders = string.Join(", ", roleCodes.Select((_, i) => $"{{{i + 1}}}"));
            var parameters = new object[] { tenantId }.Concat(roleCodes.Cast<object>()).ToArray();
            var sql = $@"SELECT DISTINCT {Columns}
                         FROM users u
                         JOIN userroles ur ON ur.UserId = u.Id
                         JOIN roles r ON r.Id = ur.RoleId
                         WHERE u.TenantId = {{0}} AND u.IsDeleted = 0 AND u.IsEnabled = 1
                           AND r.IsDeleted = 0 AND r.Code IN ({placeholders})";

            var rows = await _context.Database.SqlQueryRaw<UserRow>(sql, parameters).ToListAsync(cancellationToken);
            return rows.Select(ToUser).ToList();
        }

        public async Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default)
        {
            var separator = permission.IndexOf(CatalogCode.Separator, StringComparison.Ordinal);
            if (separator <= 0) return Array.Empty<DirectoryUser>();
            var moduleAccess = permission[..separator] + CatalogCode.Separator + CatalogCode.AccessAction;

            // A grant counts only through a non-deleted role of the user's own tenant and an active catalog code.
            const string Grants = @"EXISTS (SELECT 1 FROM userroles gur
                                      JOIN roles gr ON gr.Id = gur.RoleId AND gr.TenantId = u.TenantId AND gr.IsDeleted = 0
                                      JOIN rolepermissions grp ON grp.RoleId = gr.Id
                                      JOIN permissions gp ON gp.Id = grp.PermissionId AND gp.IsActive = 1 AND gp.IsDeleted = 0
                                      WHERE gur.UserId = u.Id AND gp.Code = {CODE})";
            var sql = $@"SELECT {Columns}
                         FROM users u
                         WHERE u.TenantId = {{0}} AND u.IsDeleted = 0 AND u.IsEnabled = 1
                           AND (({Grants.Replace("{CODE}", "{1}")} AND {Grants.Replace("{CODE}", "{2}")})
                                OR ({{3}} = 1 AND EXISTS (SELECT 1 FROM userroles aur
                                      JOIN roles ar ON ar.Id = aur.RoleId AND ar.TenantId = u.TenantId AND ar.IsDeleted = 0
                                      WHERE aur.UserId = u.Id AND ar.IsSystem = 1 AND ar.Code = {{4}})))
                         ORDER BY u.Username";

            var rows = await _context.Database
                .SqlQueryRaw<UserRow>(sql, tenantId, permission, moduleAccess, includeAdministrators ? 1 : 0, AppRoles.Admin)
                .ToListAsync(cancellationToken);
            return rows.Select(ToUser).ToList();
        }

        private static DirectoryUser ToUser(UserRow row)
        {
            var name = $"{row.FirstName} {row.LastName}".Trim();
            return new DirectoryUser(row.Id, row.Username, row.Email ?? string.Empty, name.Length > 0 ? name : row.Username);
        }
    }
}
