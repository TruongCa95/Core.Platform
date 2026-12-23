-- Rollback of the Auth service's Flyway V8 (organization units and roles held in a unit), HR extension Phase 1.
--
-- What: drops UserUnitRoles, OrgUnits, OrgUnitTypes, their triggers and Permissions.IsUnitScopable, and removes V8 and V9 (V9 = OrgUnitTypes.CanOwnData) from
--       the Flyway history so the previous Auth service version starts cleanly.
-- Why:  Flyway has no "down" migration; this is the documented way back (docs/plans/01-center-rbac-plan.md, section 9).
-- Where: the Auth database, only together with deploying the Auth service version before V8. Stop the Auth service
--       first and take a backup. Every unit, unit type and role held in a unit is lost (tenant-wide roles in
--       UserRoles are untouched).
-- Re-runnable: yes (IF EXISTS everywhere), except the DROP COLUMN line (see below).
-- Verify: the last two SELECTs return no row.

-- DDL commits implicitly in MySQL, so there is no transaction: the backup is the safety net.

SELECT COUNT(*) AS unit_roles_to_drop FROM `UserUnitRoles`;
SELECT COUNT(*) AS units_to_drop FROM `OrgUnits`;
SELECT COUNT(*) AS unit_types_to_drop FROM `OrgUnitTypes`;

DROP TRIGGER IF EXISTS `TR_UserUnitRoles_SameTenant_Insert`;
DROP TRIGGER IF EXISTS `TR_UserUnitRoles_SameTenant_Update`;
DROP TRIGGER IF EXISTS `TR_OrgUnits_SameTenant_Insert`;
DROP TRIGGER IF EXISTS `TR_OrgUnits_SameTenant_Update`;
DROP TABLE IF EXISTS `UserUnitRoles`;
DROP TABLE IF EXISTS `OrgUnits`;
DROP TABLE IF EXISTS `OrgUnitTypes`;

-- MySQL 8.0 has no DROP COLUMN IF EXISTS: run this line only when the column exists.
ALTER TABLE `Permissions` DROP COLUMN `IsUnitScopable`;

DELETE FROM `flyway_schema_history` WHERE `version` IN ('8', '9');

SELECT TABLE_NAME FROM information_schema.TABLES
 WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME IN ('OrgUnitTypes', 'OrgUnits', 'UserUnitRoles');
SELECT COLUMN_NAME FROM information_schema.COLUMNS
 WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Permissions' AND COLUMN_NAME = 'IsUnitScopable';
