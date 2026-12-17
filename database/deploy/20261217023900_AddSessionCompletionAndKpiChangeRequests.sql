START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    ALTER TABLE `TimeSheets` ADD `CompletedAt` datetime(6) NULL;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    ALTER TABLE `TimeSheets` ADD `CompletedBy` varchar(256) CHARACTER SET utf8mb4 NOT NULL DEFAULT '';

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    UPDATE `TimeSheets` SET `CompletedAt` = UTC_TIMESTAMP(6), `CompletedBy` = 'migration' WHERE `CompletedAt` IS NULL AND `Date` < DATE(DATE_ADD(UTC_TIMESTAMP(), INTERVAL 7 HOUR));

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    CREATE TABLE `KpiChangeRequests` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `ClassroomId` char(36) COLLATE ascii_general_ci NOT NULL,
        `Year` int NOT NULL,
        `Month` int NOT NULL,
        `CurrentKPI` int NULL,
        `RequestedKPI` int NOT NULL,
        `Note` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
        `Reason` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
        `Status` int NOT NULL,
        `RequestedById` char(36) COLLATE ascii_general_ci NULL,
        `RequestedBy` varchar(256) CHARACTER SET utf8mb4 NOT NULL,
        `RequestedAt` datetime(6) NOT NULL,
        `ReviewedById` char(36) COLLATE ascii_general_ci NULL,
        `ReviewedBy` varchar(256) CHARACTER SET utf8mb4 NOT NULL,
        `ReviewedAt` datetime(6) NULL,
        `ReviewNote` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_KpiChangeRequests` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    CREATE INDEX `IX_KpiChangeRequests_ClassroomId_Year_Month` ON `KpiChangeRequests` (`ClassroomId`, `Year`, `Month`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    CREATE INDEX `IX_KpiChangeRequests_Year_Month_Status` ON `KpiChangeRequests` (`Year`, `Month`, `Status`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261217023900_AddSessionCompletionAndKpiChangeRequests') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261217023900_AddSessionCompletionAndKpiChangeRequests', '8.0.16');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

