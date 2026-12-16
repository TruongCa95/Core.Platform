# Permission enforcement: operations

Every business-API decision comes from the **permission matrix**: the Auth service's versioned context. There are no
modes, no old role rules and no role or permission claims in tokens.

| Situation | Response |
|---|---|
| Missing module access or action permission | 403 |
| User or tenant no longer active | 401 |
| Auth service unreachable | 503 within 5 s (V) for every business request of the tenant, until it is back. There is no grace period (D7). |
| High-risk operation (month lock/finalize/reopen, salary and KPI changes) | Confirmed again just before commit. If the permission was revoked meanwhile, the write is rolled back (403). |

The ADMIN role of each tenant is the system role and always holds every permission. Every other role holds only what
is ticked in **Quản trị hệ thống → Ma trận phân quyền**.

## 1. Register the business API as a service client (each environment)

The business API refuses to start without its service client secret.

### Local development

The secret is already in Core.Platform's .NET user-secrets (`Authorization:ClientSecret`).

1. Run `database/setup/local-service-client.sql` once against the local Auth database. It holds only the BCrypt
   hash of that secret.
2. Restart the Auth service and Core.Platform.

### Other environments

1. Generate a long random secret and keep it in the secret store.
2. Insert its BCrypt hash:

   ```sql
   INSERT INTO ServiceClients (Id, ClientId, SecretHash, AllowedScopes, IsEnabled, Description)
   VALUES (UUID(), 'core-platform', '<bcrypt hash>', 'authz.context.read authz.version.read directory.read', 1, 'Core.Platform business API');
   ```

3. Give the business API the secret through the environment: `Authorization__ClientSecret=<secret>`.

The client needs three scopes: `authz.context.read` and `authz.version.read` (authorization) and `directory.read`
(the user directory: names, recipients of notifications, who holds a permission). An existing `core-platform`
client gets `directory.read` from the auth service's Flyway migration V7. Without it, authorization still works but
every call that needs the directory fails with 503. Deploy the auth service (V7) before the business API.

## 2. Give the roles their permissions

Tick each role's permissions per module on the permission matrix and click Save for that role. Each save:
- takes effect within 5 s;
- is recorded in the history;
- is refused when another administrator saved meanwhile.

A role with nothing ticked can do nothing in the business API.

The signed mapping and SQL seed (`docs/authorization/role-mapping-draft.md`, `database/authorization/generate-seed.mjs`) remain optional, for one reviewed
starting point across all tenants.

## 3. Configuration reference ("Authorization" section of the business API)

| Key | Default | Meaning |
|---|---|---|
| VersionCheckSeconds | 5 | V: the longest a decision may rely on an unconfirmed policy version |
| ContextMaxAgeSeconds | 300 | Memory bound for cached contexts (a version match is always required too) |
| MaxCachedContexts / MaxCachedTenants | 10000 / 1000 | Cache size limits |
| ServiceBaseUrl | JwtSettings:Authority | Base address of the Auth service |
| ClientId / ClientSecret | core-platform / — | Service client; the secret only from user-secrets or the environment |
