-- Phase F5 — tenant ownership report (read-only). Gate 1 of the Phase 4 backfill.
--
-- Run it yourself on a COPY of production:  mysql --database=<copy> < database/reports/tenant-ownership-report.sql > report.txt
-- It changes nothing: it only reads, and uses session TEMPORARY tables (needs the CREATE TEMPORARY TABLES
-- privilege), which disappear when the session ends. It outputs ids and counts only, never names or other data.
--
-- For every row of every business table it collects the tenant each piece of ownership evidence points to
-- (for example ClassRooms.TeacherId -> Users.TenantId) and classifies the row:
--   RESOLVED                every piece of evidence names the same single tenant
--   RESOLVED_WITH_ORPHAN    one tenant, but some reference points to a row that does not exist
--   CONFLICT                evidence names more than one tenant
--   ORPHAN                  references exist but point to rows that do not exist; no tenant
--   UNRESOLVED              no evidence at all (NULL references, or a table with no ownership evidence)
-- Evidence is never sufficient on its own: the data owner decides (register.md). CreatedBy is a username, unique
-- only per tenant, and is deliberately not used.
--
-- Collations differ between the Auth tables (utf8mb4_unicode_ci) and the business tables, so every join converts
-- explicitly; the comparison is exact (ids are GUIDs).

DROP TEMPORARY TABLE IF EXISTS ev;
CREATE TEMPORARY TABLE ev (
  tbl         varchar(64) NOT NULL,
  id          varchar(36) NOT NULL,
  source      varchar(100) NOT NULL,
  ref_present tinyint NOT NULL,     -- the referencing column has a value
  ref_found   tinyint NOT NULL,     -- ... and the referenced row exists
  tenant      varchar(36) NULL,
  KEY (tbl, id)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

-- The tenant of each user (the root of all evidence).
DROP TEMPORARY TABLE IF EXISTS u;
CREATE TEMPORARY TABLE u (id varchar(36) PRIMARY KEY, tenant varchar(36) NOT NULL)
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
INSERT INTO u SELECT Id, TenantId FROM Users;

-- The tenant of each classroom, through its teacher. A classroom may also be ORPHAN or UNRESOLVED itself.
DROP TEMPORARY TABLE IF EXISTS cls;
CREATE TEMPORARY TABLE cls (id varchar(36) PRIMARY KEY, tenant varchar(36) NULL)
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
INSERT INTO cls SELECT CONVERT(c.Id USING utf8mb4), u.tenant
  FROM ClassRooms c LEFT JOIN u ON u.id = CONVERT(c.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

-- ---------------------------------------------------------------- evidence

INSERT INTO ev SELECT 'ClassRooms', c.Id, 'TeacherId->Users', c.TeacherId IS NOT NULL, u.id IS NOT NULL, u.tenant
  FROM ClassRooms c LEFT JOIN u ON u.id = CONVERT(c.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

INSERT INTO ev SELECT 'timesheetschedules', s.Id, 'TeacherId->Users', s.TeacherId IS NOT NULL, u.id IS NOT NULL, u.tenant
  FROM timesheetschedules s LEFT JOIN u ON u.id = CONVERT(s.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci;
INSERT INTO ev SELECT 'timesheetschedules', s.Id, 'ClassroomId->ClassRooms', s.ClassroomId IS NOT NULL, c.id IS NOT NULL, c.tenant
  FROM timesheetschedules s LEFT JOIN cls c ON c.id = CONVERT(s.ClassroomId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

INSERT INTO ev SELECT 'TimesheetSubmissions', t.Id, 'TeacherId->Users', t.TeacherId IS NOT NULL, u.id IS NOT NULL, u.tenant
  FROM TimesheetSubmissions t LEFT JOIN u ON u.id = CONVERT(t.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

INSERT INTO ev SELECT 'ClassRoomTimeSheets', x.Id, 'ClassRoomId->ClassRooms', x.ClassRoomId IS NOT NULL, c.id IS NOT NULL, c.tenant
  FROM ClassRoomTimeSheets x LEFT JOIN cls c ON c.id = CONVERT(x.ClassRoomId USING utf8mb4) COLLATE utf8mb4_unicode_ci;
INSERT INTO ev SELECT 'ClassRoomTimeSheets', x.Id, 'TeacherId->Users', 1, u.id IS NOT NULL, u.tenant
  FROM ClassRoomTimeSheets x LEFT JOIN u ON u.id = CONVERT(x.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci
  WHERE x.TeacherId IS NOT NULL;   -- NULL means "the class's own teacher": no separate evidence

INSERT INTO ev SELECT 'TimeSheets', t.Id, 'ClassRoomTimeSheets->ClassRooms', x.Id IS NOT NULL AND x.ClassRoomId IS NOT NULL,
       c.id IS NOT NULL, c.tenant
  FROM TimeSheets t
  LEFT JOIN ClassRoomTimeSheets x ON x.TimeSheetId = t.Id
  LEFT JOIN cls c ON c.id = CONVERT(x.ClassRoomId USING utf8mb4) COLLATE utf8mb4_unicode_ci;
INSERT INTO ev SELECT 'TimeSheets', t.Id, 'ClassRoomTimeSheets.TeacherId->Users', 1, u.id IS NOT NULL, u.tenant
  FROM TimeSheets t JOIN ClassRoomTimeSheets x ON x.TimeSheetId = t.Id
  LEFT JOIN u ON u.id = CONVERT(x.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci
  WHERE x.TeacherId IS NOT NULL;
INSERT INTO ev SELECT 'TimeSheets', t.Id, 'TeacherId->Users', 1, u.id IS NOT NULL, u.tenant
  FROM TimeSheets t LEFT JOIN u ON u.id = CONVERT(t.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci
  WHERE t.TeacherId IS NOT NULL;   -- live-only column, not mapped by EF

INSERT INTO ev SELECT 'StudentClasses', sc.Id, 'ClassId->ClassRooms', 1, c.id IS NOT NULL, c.tenant
  FROM StudentClasses sc LEFT JOIN cls c ON c.id = CONVERT(sc.ClassId USING utf8mb4) COLLATE utf8mb4_unicode_ci;
INSERT INTO ev SELECT 'StudentClasses', sc.Id, 'TeacherId->Users', 1, u.id IS NOT NULL, u.tenant
  FROM StudentClasses sc LEFT JOIN u ON u.id = CONVERT(sc.TeacherId USING utf8mb4) COLLATE utf8mb4_unicode_ci
  WHERE sc.TeacherId IS NOT NULL;

INSERT INTO ev SELECT 'Students', s.Id, 'StudentClasses->ClassRooms', sc.Id IS NOT NULL, c.id IS NOT NULL, c.tenant
  FROM Students s
  LEFT JOIN StudentClasses sc ON sc.StudentId = s.Id
  LEFT JOIN cls c ON c.id = CONVERT(sc.ClassId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

-- ref_found means the referenced timesheet / student exists; its tenant comes from its classes.
INSERT INTO ev SELECT 'TimesheetReviews', r.Id, 'TimesheetId->ClassRoomTimeSheets->ClassRooms', r.TimesheetId IS NOT NULL,
       ts.Id IS NOT NULL, c.tenant
  FROM TimesheetReviews r
  LEFT JOIN TimeSheets ts ON CONVERT(ts.Id USING utf8mb4) COLLATE utf8mb4_0900_ai_ci = r.TimesheetId
  LEFT JOIN ClassRoomTimeSheets x ON x.TimeSheetId = ts.Id
  LEFT JOIN cls c ON c.id = CONVERT(x.ClassRoomId USING utf8mb4) COLLATE utf8mb4_unicode_ci;
INSERT INTO ev SELECT 'TimesheetReviews', r.Id, 'StudentId->StudentClasses->ClassRooms', r.StudentId IS NOT NULL,
       st.Id IS NOT NULL, c.tenant
  FROM TimesheetReviews r
  LEFT JOIN Students st ON CONVERT(st.Id USING utf8mb4) COLLATE utf8mb4_0900_ai_ci = r.StudentId
  LEFT JOIN StudentClasses sc ON sc.StudentId = st.Id
  LEFT JOIN cls c ON c.id = CONVERT(sc.ClassId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

INSERT INTO ev SELECT 'TeacherClassMonthlyKPIs', k.Id, 'ClassroomId->ClassRooms', 1, c.id IS NOT NULL, c.tenant
  FROM TeacherClassMonthlyKPIs k LEFT JOIN cls c ON c.id = CONVERT(k.ClassroomId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

INSERT INTO ev SELECT 'Notifications', n.Id, 'RecipientUserId->Users', 1, u.id IS NOT NULL, u.tenant
  FROM Notifications n LEFT JOIN u ON u.id = CONVERT(n.RecipientUserId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

INSERT INTO ev SELECT 'Announcements', a.Id, 'TenantId->Tenants', a.TenantId <> '', t.Id IS NOT NULL, t.Id
  FROM Announcements a LEFT JOIN tenants t ON t.Id = CONVERT(a.TenantId USING utf8mb4) COLLATE utf8mb4_unicode_ci;

-- Tables with no ownership evidence at all: every row is UNRESOLVED until the owner decides T, G, C or X.
INSERT INTO ev SELECT 'TimesheetPeriods', Id, 'none', 0, 0, NULL FROM TimesheetPeriods;
INSERT INTO ev SELECT 'SalaryRooms', Id, 'none', 0, 0, NULL FROM SalaryRooms;
INSERT INTO ev SELECT 'KPICriterias', Id, 'none', 0, 0, NULL FROM KPICriterias;
INSERT INTO ev SELECT 'KPIScales', Id, 'none', 0, 0, NULL FROM KPIScales;

-- ---------------------------------------------------------------- classification

DROP TEMPORARY TABLE IF EXISTS rowstatus;
CREATE TEMPORARY TABLE rowstatus CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci AS
SELECT tbl, id,
       COUNT(DISTINCT tenant) AS tenants,
       MIN(tenant) AS tenant,
       SUM(ref_present = 1 AND ref_found = 0) AS orphan_refs,
       CASE
         WHEN COUNT(DISTINCT tenant) > 1 THEN 'CONFLICT'
         WHEN COUNT(DISTINCT tenant) = 1 AND SUM(ref_present = 1 AND ref_found = 0) > 0 THEN 'RESOLVED_WITH_ORPHAN'
         WHEN COUNT(DISTINCT tenant) = 1 THEN 'RESOLVED'
         WHEN SUM(ref_present = 1 AND ref_found = 0) > 0 THEN 'ORPHAN'
         ELSE 'UNRESOLVED'
       END AS status
FROM ev GROUP BY tbl, id;

SELECT '== 1. Summary per table and status' AS section;
SELECT tbl AS `table`, status, COUNT(*) AS `rows` FROM rowstatus GROUP BY tbl, status ORDER BY tbl, status;

SELECT '== 2. Resolved rows per table and tenant' AS section;
SELECT tbl AS `table`, tenant, COUNT(*) AS `rows` FROM rowstatus WHERE status = 'RESOLVED' GROUP BY tbl, tenant ORDER BY tbl, tenant;

SELECT '== 3. Rows needing a decision (ids only): every one needs an approved ownership_overrides entry' AS section;
SELECT tbl AS `table`, id, status, tenants AS distinct_tenants, orphan_refs FROM rowstatus
WHERE status <> 'RESOLVED' AND tbl NOT IN ('TimesheetPeriods', 'SalaryRooms', 'KPICriterias', 'KPIScales')
ORDER BY tbl, status, id;

SELECT '== 4. Evidence behind each conflict' AS section;
SELECT e.tbl AS `table`, e.id, e.source, e.tenant FROM ev e
JOIN rowstatus r ON r.tbl = e.tbl AND r.id = e.id
WHERE r.status = 'CONFLICT' ORDER BY e.tbl, e.id, e.source;

SELECT '== 5. Resolved rows whose tenant is deleted or not ACTIVE (owner must confirm)' AS section;
SELECT r.tbl AS `table`, r.tenant, t.Status, t.IsDeleted, COUNT(*) AS `rows` FROM rowstatus r
LEFT JOIN tenants t ON t.Id = r.tenant
WHERE r.status IN ('RESOLVED', 'RESOLVED_WITH_ORPHAN') AND (t.Id IS NULL OR t.IsDeleted = 1 OR t.Status <> 'ACTIVE')
GROUP BY r.tbl, r.tenant, t.Status, t.IsDeleted ORDER BY r.tbl, r.tenant;

DROP TEMPORARY TABLE IF EXISTS rowstatus;
DROP TEMPORARY TABLE IF EXISTS ev;
DROP TEMPORARY TABLE IF EXISTS cls;
DROP TEMPORARY TABLE IF EXISTS u;
