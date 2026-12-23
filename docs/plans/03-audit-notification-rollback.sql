-- Rollback of 20261223100833_AddAudit (plan docs/plans/03-audit-notification-plan.md).
-- What:  drops AuditEntries, removes TargetRoute / TargetQuery from Notifications, recreates the (empty) table
--        WorkScheduleChangeLogs of 20261223065012_AddWorkSchedule, and removes the migration history row.
-- Warning: every audit line is lost, and the old WorkScheduleChangeLogs lines are NOT restored.
-- Run on: the business database `timesheet`. Re-runnable: yes (guarded).
-- Before:  SELECT COUNT(*) FROM `AuditEntries`;   -- lines that will be lost
-- After:   SELECT MigrationId FROM `__EFMigrationsHistory` WHERE MigrationId LIKE '%AddAudit';   -- no row
START TRANSACTION;

DROP TABLE IF EXISTS `AuditEntries`;

DROP PROCEDURE IF EXISTS RollbackAudit;
DELIMITER //
CREATE PROCEDURE RollbackAudit()
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notifications' AND COLUMN_NAME = 'TargetQuery') THEN
        ALTER TABLE `Notifications` DROP COLUMN `TargetQuery`;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notifications' AND COLUMN_NAME = 'TargetRoute') THEN
        ALTER TABLE `Notifications` DROP COLUMN `TargetRoute`;
    END IF;
END //
DELIMITER ;
CALL RollbackAudit();
DROP PROCEDURE RollbackAudit;

CREATE TABLE IF NOT EXISTS `WorkScheduleChangeLogs` (
    `Id` char(36) COLLATE ascii_general_ci NOT NULL,
    `ActorId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `ChangedAtUtc` datetime(6) NOT NULL,
    `Action` int NOT NULL,
    `SourceKey` varchar(100) CHARACTER SET utf8mb4 NULL,
    `RuleId` char(36) COLLATE ascii_general_ci NULL,
    `ShiftId` char(36) COLLATE ascii_general_ci NULL,
    `EmployeeId` char(36) COLLATE ascii_general_ci NULL,
    `OrgUnitId` char(36) COLLATE ascii_general_ci NULL,
    `Before` varchar(1000) CHARACTER SET utf8mb4 NULL,
    `After` varchar(1000) CHARACTER SET utf8mb4 NULL,
    `Reason` varchar(500) CHARACTER SET utf8mb4 NULL,
    `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `IsActive` tinyint(1) NOT NULL,
    `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
    `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
    `CreatedDate` datetime(6) NOT NULL,
    `UpdatedDate` datetime(6) NOT NULL,
    CONSTRAINT `PK_WorkScheduleChangeLogs` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223100833_AddAudit';

COMMIT;
