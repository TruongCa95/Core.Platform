START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    ALTER TABLE `Students` ADD `OrgUnitId` char(36) COLLATE ascii_general_ci NULL;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    ALTER TABLE `ClassRooms` ADD `DeliveryMode` int NOT NULL DEFAULT 1;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    ALTER TABLE `ClassRooms` ADD `OrgUnitId` char(36) COLLATE ascii_general_ci NULL;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE TABLE `Employees` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `Code` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `FullName` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
        `UserId` char(36) COLLATE ascii_general_ci NULL,
        `Status` int NOT NULL,
        `Note` varchar(500) CHARACTER SET utf8mb4 NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_Employees` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE TABLE `Positions` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `Code` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `Name` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `IsTeaching` tinyint(1) NOT NULL,
        `DisplayOrder` int NOT NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_Positions` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE TABLE `EmployeeAssignments` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `EmployeeId` char(36) COLLATE ascii_general_ci NOT NULL,
        `OrgUnitId` char(36) COLLATE ascii_general_ci NOT NULL,
        `PositionId` char(36) COLLATE ascii_general_ci NOT NULL,
        `EffectiveFrom` date NOT NULL,
        `EffectiveTo` date NULL,
        `Note` varchar(500) CHARACTER SET utf8mb4 NULL,
        `TenantId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_EmployeeAssignments` PRIMARY KEY (`Id`),
        CONSTRAINT `FK_EmployeeAssignments_Employees_EmployeeId` FOREIGN KEY (`EmployeeId`) REFERENCES `Employees` (`Id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_EmployeeAssignments_Positions_PositionId` FOREIGN KEY (`PositionId`) REFERENCES `Positions` (`Id`) ON DELETE RESTRICT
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE INDEX `IX_Students_TenantId_OrgUnitId` ON `Students` (`TenantId`, `OrgUnitId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE INDEX `IX_ClassRooms_TenantId_OrgUnitId` ON `ClassRooms` (`TenantId`, `OrgUnitId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE INDEX `IX_EmployeeAssignments_EmployeeId` ON `EmployeeAssignments` (`EmployeeId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE INDEX `IX_EmployeeAssignments_PositionId` ON `EmployeeAssignments` (`PositionId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE INDEX `IX_EmployeeAssignments_TenantId_OrgUnitId_EffectiveFrom` ON `EmployeeAssignments` (`TenantId`, `OrgUnitId`, `EffectiveFrom`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE UNIQUE INDEX `IX_Employees_TenantId_Code` ON `Employees` (`TenantId`, `Code`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE UNIQUE INDEX `IX_Employees_TenantId_UserId` ON `Employees` (`TenantId`, `UserId`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    CREATE UNIQUE INDEX `IX_Positions_TenantId_Code` ON `Positions` (`TenantId`, `Code`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261222062021_AddOrganizationUnits') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261222062021_AddOrganizationUnits', '8.0.16');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

