-- Assigns ALL existing business data to the one tenant that owns it (Phase 4 of the tenant isolation).
--
-- What: sets TenantId on every row that has none yet (TenantId = ''). Rows that already have a tenant are not touched,
--       so it can be run again. Announcements already carry their TenantId and are not part of it.
-- Why:  the AddTenantIsolation migration adds the column empty. A row with no tenant is invisible to every tenant,
--       so until this script has run the API shows no data at all (it fails closed).
-- Where: the `timesheet` database, AFTER the AddTenantIsolation migration. Rehearse on a copy of production first and
--       take a backup (decision D16, gates 4 and 5 of docs/authorization/ownership-register.md).
-- How:  run the numbered steps one at a time, in the SAME connection (the @variables are session-scoped). Nothing is
--       changed until step 3.
-- Assumption (confirmed by the data owner): every existing row belongs to ONE tenant.

-- Pick the database the API uses: a session with another default schema would change (or read) the wrong tables.
USE `timesheet`;

SET @tenant_id := '<TENANT_ID>';   -- the tenant id (tenants.id) of the unit that owns the existing data

-- 1) Check the id, and preview how many rows will be assigned in each table. Expect your own tenant's name below.
SELECT id, name, slug, status FROM tenants WHERE id = @tenant_id;   -- must return exactly one row
SELECT * FROM (
  SELECT 'ClassRooms' AS table_name, COUNT(*) AS rows_without_tenant FROM `ClassRooms` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'Students' AS table_name, COUNT(*) AS rows_without_tenant FROM `Students` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'StudentClasses' AS table_name, COUNT(*) AS rows_without_tenant FROM `StudentClasses` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'ClassRoomTimeSheets' AS table_name, COUNT(*) AS rows_without_tenant FROM `ClassRoomTimeSheets` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimeSheets' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimeSheets` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimesheetReviews' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimesheetReviews` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'timesheetschedules' AS table_name, COUNT(*) AS rows_without_tenant FROM `timesheetschedules` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimesheetPeriods' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimesheetPeriods` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimesheetSubmissions' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimesheetSubmissions` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'Notifications' AS table_name, COUNT(*) AS rows_without_tenant FROM `Notifications` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'SalaryRooms' AS table_name, COUNT(*) AS rows_without_tenant FROM `SalaryRooms` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'KPICriterias' AS table_name, COUNT(*) AS rows_without_tenant FROM `KPICriterias` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'KPIScales' AS table_name, COUNT(*) AS rows_without_tenant FROM `KPIScales` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TeacherClassMonthlyKPIs' AS table_name, COUNT(*) AS rows_without_tenant FROM `TeacherClassMonthlyKPIs` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'KpiChangeRequests' AS table_name, COUNT(*) AS rows_without_tenant FROM `KpiChangeRequests` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TaxContractTypes' AS table_name, COUNT(*) AS rows_without_tenant FROM `TaxContractTypes` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TaxRules' AS table_name, COUNT(*) AS rows_without_tenant FROM `TaxRules` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TeacherTaxProfiles' AS table_name, COUNT(*) AS rows_without_tenant FROM `TeacherTaxProfiles` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'PayrollPayments' AS table_name, COUNT(*) AS rows_without_tenant FROM `PayrollPayments` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'PayrollAdjustments' AS table_name, COUNT(*) AS rows_without_tenant FROM `PayrollAdjustments` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'RevenueEntries' AS table_name, COUNT(*) AS rows_without_tenant FROM `RevenueEntries` WHERE CHAR_LENGTH(`TenantId`) = 0
) AS before_assign;

-- 2) Backup: the AddTenantIsolation migration only added empty columns, so the data itself is unchanged by this
--    script apart from TenantId. Take a full dump (mysqldump) before step 3.

-- 3) Assign. One transaction: either every table is assigned or none.
--    MySQL Workbench starts sessions in "safe update" mode, which refuses an UPDATE whose WHERE has no key column
--    (error 1175). The updates below filter on TenantId on purpose, so it is switched off for this session only.
--    If a previous attempt stopped halfway, run ROLLBACK; first: its earlier UPDATEs are still pending.
SET SQL_SAFE_UPDATES = 0;
START TRANSACTION;

UPDATE `ClassRooms` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `Students` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `StudentClasses` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `ClassRoomTimeSheets` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TimeSheets` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TimesheetReviews` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `timesheetschedules` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TimesheetPeriods` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TimesheetSubmissions` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `Notifications` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `SalaryRooms` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `KPICriterias` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `KPIScales` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TeacherClassMonthlyKPIs` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `KpiChangeRequests` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TaxContractTypes` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TaxRules` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `TeacherTaxProfiles` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `PayrollPayments` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `PayrollAdjustments` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;
UPDATE `RevenueEntries` SET `TenantId` = @tenant_id WHERE CHAR_LENGTH(`TenantId`) = 0;

-- 4) Verify BEFORE committing: every table must show 0 rows without a tenant, and the only tenant in each table
--    must be the one above. If anything looks wrong, run ROLLBACK; instead of COMMIT.
SELECT * FROM (
  SELECT 'ClassRooms' AS table_name, COUNT(*) AS rows_without_tenant FROM `ClassRooms` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'Students' AS table_name, COUNT(*) AS rows_without_tenant FROM `Students` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'StudentClasses' AS table_name, COUNT(*) AS rows_without_tenant FROM `StudentClasses` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'ClassRoomTimeSheets' AS table_name, COUNT(*) AS rows_without_tenant FROM `ClassRoomTimeSheets` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimeSheets' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimeSheets` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimesheetReviews' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimesheetReviews` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'timesheetschedules' AS table_name, COUNT(*) AS rows_without_tenant FROM `timesheetschedules` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimesheetPeriods' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimesheetPeriods` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TimesheetSubmissions' AS table_name, COUNT(*) AS rows_without_tenant FROM `TimesheetSubmissions` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'Notifications' AS table_name, COUNT(*) AS rows_without_tenant FROM `Notifications` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'SalaryRooms' AS table_name, COUNT(*) AS rows_without_tenant FROM `SalaryRooms` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'KPICriterias' AS table_name, COUNT(*) AS rows_without_tenant FROM `KPICriterias` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'KPIScales' AS table_name, COUNT(*) AS rows_without_tenant FROM `KPIScales` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TeacherClassMonthlyKPIs' AS table_name, COUNT(*) AS rows_without_tenant FROM `TeacherClassMonthlyKPIs` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'KpiChangeRequests' AS table_name, COUNT(*) AS rows_without_tenant FROM `KpiChangeRequests` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TaxContractTypes' AS table_name, COUNT(*) AS rows_without_tenant FROM `TaxContractTypes` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TaxRules' AS table_name, COUNT(*) AS rows_without_tenant FROM `TaxRules` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'TeacherTaxProfiles' AS table_name, COUNT(*) AS rows_without_tenant FROM `TeacherTaxProfiles` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'PayrollPayments' AS table_name, COUNT(*) AS rows_without_tenant FROM `PayrollPayments` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'PayrollAdjustments' AS table_name, COUNT(*) AS rows_without_tenant FROM `PayrollAdjustments` WHERE CHAR_LENGTH(`TenantId`) = 0
  UNION ALL
  SELECT 'RevenueEntries' AS table_name, COUNT(*) AS rows_without_tenant FROM `RevenueEntries` WHERE CHAR_LENGTH(`TenantId`) = 0
) AS after_assign;
SELECT 'ClassRooms' AS table_name, `TenantId`, COUNT(*) AS row_count FROM `ClassRooms` GROUP BY `TenantId`
UNION ALL SELECT 'TimeSheets', `TenantId`, COUNT(*) FROM `TimeSheets` GROUP BY `TenantId`
UNION ALL SELECT 'Students', `TenantId`, COUNT(*) FROM `Students` GROUP BY `TenantId`
UNION ALL SELECT 'PayrollPayments', `TenantId`, COUNT(*) FROM `PayrollPayments` GROUP BY `TenantId`;

COMMIT;
-- ROLLBACK;
SET SQL_SAFE_UPDATES = 1;
