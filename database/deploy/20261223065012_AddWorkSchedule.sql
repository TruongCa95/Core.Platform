START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE TABLE `WorkConflictReviews` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `WorkSourceKey` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `TeachingScheduleId` char(36) COLLATE ascii_general_ci NOT NULL,
        `OrgUnitId` char(36) COLLATE ascii_general_ci NOT NULL,
        `ReviewedBy` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `ReviewedAtUtc` datetime(6) NOT NULL,
        `Note` varchar(500) CHARACTER SET utf8mb4 NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_WorkConflictReviews` PRIMARY KEY (`Id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE TABLE `WorkScheduleChangeLogs` (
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

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE TABLE `WorkScheduleEntries` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `SourceKey` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `Origin` int NOT NULL,
        `RuleId` char(36) COLLATE ascii_general_ci NULL,
        `WorkDate` date NOT NULL,
        `EmployeeId` char(36) COLLATE ascii_general_ci NOT NULL,
        `SubstitutedFromEmployeeId` char(36) COLLATE ascii_general_ci NULL,
        `WorkShiftId` char(36) COLLATE ascii_general_ci NULL,
        `ShiftName` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `StartTime` time NOT NULL,
        `EndTime` time NOT NULL,
        `BreakMinutes` int NOT NULL,
        `TimeZoneId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `OrgUnitId` char(36) COLLATE ascii_general_ci NOT NULL,
        `PositionId` char(36) COLLATE ascii_general_ci NOT NULL,
        `Status` int NOT NULL,
        `CancelReason` varchar(500) CHARACTER SET utf8mb4 NULL,
        `Note` varchar(500) CHARACTER SET utf8mb4 NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_WorkScheduleEntries` PRIMARY KEY (`Id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE TABLE `WorkScheduleRules` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `EmployeeId` char(36) COLLATE ascii_general_ci NOT NULL,
        `WorkShiftId` char(36) COLLATE ascii_general_ci NULL,
        `ShiftName` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `StartTime` time NOT NULL,
        `EndTime` time NOT NULL,
        `BreakMinutes` int NOT NULL,
        `TimeZoneId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `OrgUnitId` char(36) COLLATE ascii_general_ci NOT NULL,
        `PositionId` char(36) COLLATE ascii_general_ci NOT NULL,
        `DaysOfWeek` int NOT NULL,
        `EffectiveFrom` date NOT NULL,
        `EffectiveTo` date NULL,
        `Note` varchar(500) CHARACTER SET utf8mb4 NULL,
        `Version` int NOT NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_WorkScheduleRules` PRIMARY KEY (`Id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE TABLE `WorkShifts` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `Code` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `Name` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `StartTime` time NOT NULL,
        `EndTime` time NOT NULL,
        `BreakMinutes` int NOT NULL,
        `TimeZoneId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `OrgUnitId` char(36) COLLATE ascii_general_ci NULL,
        `ValidFrom` date NULL,
        `ValidTo` date NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_WorkShifts` PRIMARY KEY (`Id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE UNIQUE INDEX `IX_WorkConflictReviews_TenantId_WorkSourceKey_TeachingScheduleId` ON `WorkConflictReviews` (`TenantId`, `WorkSourceKey`, `TeachingScheduleId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkScheduleChangeLogs_TenantId_ChangedAtUtc` ON `WorkScheduleChangeLogs` (`TenantId`, `ChangedAtUtc`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkScheduleChangeLogs_TenantId_OrgUnitId_ChangedAtUtc` ON `WorkScheduleChangeLogs` (`TenantId`, `OrgUnitId`, `ChangedAtUtc`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkScheduleEntries_TenantId_EmployeeId_WorkDate` ON `WorkScheduleEntries` (`TenantId`, `EmployeeId`, `WorkDate`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkScheduleEntries_TenantId_OrgUnitId_WorkDate` ON `WorkScheduleEntries` (`TenantId`, `OrgUnitId`, `WorkDate`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE UNIQUE INDEX `IX_WorkScheduleEntries_TenantId_SourceKey` ON `WorkScheduleEntries` (`TenantId`, `SourceKey`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkScheduleRules_TenantId_EmployeeId_EffectiveFrom` ON `WorkScheduleRules` (`TenantId`, `EmployeeId`, `EffectiveFrom`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkScheduleRules_TenantId_OrgUnitId` ON `WorkScheduleRules` (`TenantId`, `OrgUnitId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE UNIQUE INDEX `IX_WorkShifts_TenantId_Code` ON `WorkShifts` (`TenantId`, `Code`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    CREATE INDEX `IX_WorkShifts_TenantId_OrgUnitId` ON `WorkShifts` (`TenantId`, `OrgUnitId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223065012_AddWorkSchedule') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261223065012_AddWorkSchedule', '8.0.16');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

