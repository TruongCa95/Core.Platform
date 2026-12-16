#!/usr/bin/env node
// Generates the Phase 2 role → permission seed from the SIGNED mapping (D20), and a read-only dry-run preview.
//
//   node generate-seed.mjs <role-mapping.md> <output-dir>
//
// Refuses to generate anything while:
//   - a cell still holds "?" (an open decision), or holds anything other than "✓" or nothing;
//   - the approval table lacks a business or a security approver (name, date and reference);
//   - a ticked code is not in the catalog (business codes: docs/authorization/catalog/core-platform-catalog.json; Auth codes:
//     USER_ADMIN.* / AUTHZ_ADMIN.*).
//
// Output:
//   seed.sql     additive only: grants exactly the ticked cells to every tenant's role with that code (platform
//                tenants excluded), increments every tenant's policy version, all in one transaction. Aborts
//                without changing anything if a ticked code is not an active catalog code in the database.
//   preview.sql  read-only dry run: per user, the roles and the effective permissions they would have after the
//                seed. Run it before the seed and review it together with the shadow-mode log.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const [, , mappingPath, outDir] = process.argv;
if (!mappingPath || !outDir) {
  console.error('usage: node generate-seed.mjs <role-mapping.md> <output-dir>');
  process.exit(2);
}

const here = path.dirname(fileURLToPath(import.meta.url));
const catalog = JSON.parse(fs.readFileSync(path.join(here, '..', '..', 'docs', 'authorization', 'catalog', 'core-platform-catalog.json'), 'utf8'));
const businessCodes = new Set(catalog.permissions.map((p) => p.code));
const authCode = /^(USER_ADMIN|AUTHZ_ADMIN)\.[A-Z][A-Z0-9_]*$/;
const roleCode = /^[A-Z][A-Z0-9_]*$/;

const text = fs.readFileSync(mappingPath, 'utf8').replace(/\r\n/g, '\n');
const errors = [];
const grants = []; // [roleCode, permissionCode]

let header = null;
for (const line of text.split('\n')) {
  if (!line.startsWith('|')) { header = null; continue; }
  const cells = line.split('|').slice(1, -1).map((c) => c.trim());
  if (cells[0] === 'Permission') { header = cells; continue; }
  if (!header || /^-+$/.test(cells[0].replace(/:/g, ''))) continue;
  const code = cells[0].replace(/\*/g, '');
  if (!/^[A-Z][A-Z0-9_]*\.[A-Z][A-Z0-9_]*$/.test(code)) continue;
  if (!businessCodes.has(code) && !authCode.test(code)) errors.push(`${code}: not a catalog code`);
  for (let i = 2; i < header.length; i++) {
    const role = header[i];
    if (!roleCode.test(role)) { errors.push(`column "${role}" is not a role code`); continue; }
    const cell = cells[i] ?? '';
    if (cell === '✓') grants.push([role, code]);
    else if (cell === '?') errors.push(`${code} / ${role}: open decision ("?")`);
    else if (cell !== '') errors.push(`${code} / ${role}: unexpected cell "${cell}" (use ✓ or leave empty)`);
  }
}

const approval = (label) => {
  const row = text.split('\n').find((l) => l.startsWith(`| ${label} |`));
  const cells = row ? row.split('|').slice(2, -1).map((c) => c.trim()) : [];
  const [name, , date, reference] = cells;
  if (!name || !date || !reference) errors.push(`approval "${label}" needs a name, a date and a reference`);
  return { name, date, reference };
};
const business = approval('Approved by (business)');
const security = approval('Approved by (security)');
if (/DRAFT, not approved/.test(text)) errors.push('the file is still marked DRAFT');
if (grants.length === 0) errors.push('no grants found');
if (errors.length) {
  console.error('Refusing to generate the seed:\n  - ' + [...new Set(errors)].join('\n  - '));
  process.exit(1);
}

const sql = (s) => `'${String(s).replace(/\\/g, '\\\\').replace(/'/g, "''")}'`;
const reference = `mapping:${business.reference}`.slice(0, 100);
const values = grants.map(([r, p]) => `  (${sql(r)}, ${sql(p)})`).join(',\n');
const mappingTable = `CREATE TEMPORARY TABLE mapping_seed (RoleCode varchar(50) NOT NULL, PermissionCode varchar(100) NOT NULL,
  PRIMARY KEY (RoleCode, PermissionCode));
INSERT INTO mapping_seed (RoleCode, PermissionCode) VALUES
${values};`;
const banner = `-- Generated from ${path.basename(mappingPath)} on ${new Date().toISOString()}.
-- Approved: business ${business.name} (${business.date}, ${business.reference}); security ${security.name} (${security.date}, ${security.reference}).
-- ${grants.length} grants. Platform tenants (those with a SYSTEM_ADMIN role) are excluded.`;
// Roles of ordinary tenants only: a tenant holding a SYSTEM_ADMIN role is a platform tenant and never seeded.
const notPlatform = "r.TenantId NOT IN (SELECT x.TenantId FROM (SELECT TenantId FROM roles WHERE Code = 'SYSTEM_ADMIN' AND IsDeleted = 0) x)";

fs.mkdirSync(outDir, { recursive: true });
fs.writeFileSync(path.join(outDir, 'seed.sql'), `${banner}
-- Additive: grants only the ticked cells; never removes a grant. Run once, with the mysql client (an error stops the
-- script before COMMIT, and the open transaction is rolled back when the connection closes).
SET SESSION TRANSACTION ISOLATION LEVEL REPEATABLE READ;
START TRANSACTION;

${mappingTable}

-- Abort (error 1242) if any ticked code is not an active tenant-scope catalog code in this database.
SELECT (SELECT 1 FROM (SELECT 1 AS a UNION ALL SELECT 2) t
        WHERE EXISTS (SELECT 1 FROM mapping_seed m
                      WHERE NOT EXISTS (SELECT 1 FROM Permissions p
                                        WHERE p.Code = m.PermissionCode AND p.IsActive = 1 AND p.IsDeleted = 0 AND p.Scope = 'TENANT'))) AS abort_if_unknown_codes;

INSERT IGNORE INTO RolePermissions (RoleId, PermissionId, GrantedAt, GrantedBy)
SELECT r.Id, p.Id, UTC_TIMESTAMP(6), ${sql(reference)}
FROM roles r
JOIN mapping_seed m ON m.RoleCode = r.Code
JOIN Permissions p ON p.Code = m.PermissionCode AND p.IsActive = 1 AND p.IsDeleted = 0 AND p.Scope = 'TENANT'
WHERE r.IsDeleted = 0
  AND ${notPlatform};

-- Every tenant's cached authorization contexts must be refreshed.
UPDATE AuthorizationPolicyVersions SET Version = Version + 1, UpdatedAt = UTC_TIMESTAMP(6);
INSERT INTO AuthorizationPolicyVersions (TenantId, Version, UpdatedAt)
SELECT t.Id, 1, UTC_TIMESTAMP(6) FROM tenants t
WHERE NOT EXISTS (SELECT 1 FROM AuthorizationPolicyVersions v WHERE v.TenantId = t.Id);

COMMIT;
DROP TEMPORARY TABLE mapping_seed;
`);

fs.writeFileSync(path.join(outDir, 'preview.sql'), `${banner}
-- READ-ONLY dry run: changes no table (the mapping lives in a temporary table of this session only).
-- Shows, per active user, the roles and the permissions they would hold after seed.sql. Review it before seeding.
${mappingTable}

SELECT t.Slug AS tenant, u.Username AS username,
       GROUP_CONCAT(DISTINCT r.Code ORDER BY r.Code) AS roles,
       GROUP_CONCAT(DISTINCT p.Code ORDER BY p.Code SEPARATOR ' ') AS permissions_after_seed
FROM Users u
JOIN tenants t ON t.Id = u.TenantId
LEFT JOIN UserRoles ur ON ur.UserId = u.Id
LEFT JOIN roles r ON r.Id = ur.RoleId AND r.TenantId = u.TenantId AND r.IsDeleted = 0
LEFT JOIN (
  SELECT rp.RoleId, p.Code FROM RolePermissions rp JOIN Permissions p ON p.Id = rp.PermissionId
  WHERE p.IsActive = 1 AND p.IsDeleted = 0 AND p.Scope = 'TENANT'
  UNION
  SELECT r2.Id, m.PermissionCode FROM roles r2 JOIN mapping_seed m ON m.RoleCode = r2.Code
  WHERE r2.IsDeleted = 0
    AND ${notPlatform.replace(/\br\.TenantId/, 'r2.TenantId')}
) p ON p.RoleId = r.Id
WHERE u.IsDeleted = 0 AND u.IsEnabled = 1
GROUP BY t.Slug, u.Id, u.Username
ORDER BY t.Slug, u.Username;

-- Role codes that exist in a tenant but have no column in the mapping: their users get nothing from the seed.
SELECT DISTINCT r.Code AS unmapped_role_code
FROM roles r
WHERE r.IsDeleted = 0 AND r.Code <> 'SYSTEM_ADMIN'
  AND r.Code NOT IN (SELECT RoleCode FROM mapping_seed)
ORDER BY r.Code;

DROP TEMPORARY TABLE mapping_seed;
`);

console.log(`Generated ${grants.length} grants into ${outDir} (seed.sql, preview.sql).`);
