-- Rollback of the AddWorkSchedule migration (HR extension, Phase 2, work schedule).
--
-- What: drops the five tables the migration created and removes its row from __EFMigrationsHistory, so the Core
--       version before Phase 2 starts cleanly.
-- Why:  EF migrations are applied forward only; this is the documented way back (docs/plans/02-work-schedule-plan.md, section 9).
-- Where: the business database (`timesheet`), only together with deploying the Core version before Phase 2. Stop Core
--       first and take a backup. Every shift, rule, exception, change-log row and reviewed warning of the work
--       schedule is lost. Phase 2 changed no older table, so nothing else is touched.
-- Re-runnable: yes (IF EXISTS everywhere, and the history row is deleted by key).
-- Verify: the last two SELECTs return 0 rows.
--
-- DDL commits implicitly in MySQL, so there is no transaction: the backup is the safety net.

SELECT COUNT(*) AS shifts_to_drop FROM `WorkShifts`;
SELECT COUNT(*) AS rules_to_drop FROM `WorkScheduleRules`;
SELECT COUNT(*) AS entries_to_drop FROM `WorkScheduleEntries`;
SELECT COUNT(*) AS log_rows_to_drop FROM `WorkScheduleChangeLogs`;

DROP TABLE IF EXISTS `WorkConflictReviews`;
DROP TABLE IF EXISTS `WorkScheduleChangeLogs`;
DROP TABLE IF EXISTS `WorkScheduleEntries`;
DROP TABLE IF EXISTS `WorkScheduleRules`;
DROP TABLE IF EXISTS `WorkShifts`;

DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule';

SELECT COUNT(*) AS work_tables_left FROM information_schema.TABLES
 WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME IN ('WorkShifts', 'WorkScheduleRules', 'WorkScheduleEntries', 'WorkScheduleChangeLogs', 'WorkConflictReviews');
SELECT COUNT(*) AS history_rows_left FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule';
