START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215070938_AddPayrollPaymentsAndRevenue') THEN

    CREATE TABLE `PayrollPayments` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `TeacherId` char(36) COLLATE ascii_general_ci NOT NULL,
        `Year` int NOT NULL,
        `Month` int NOT NULL,
        `Status` int NOT NULL,
        `Sessions` int NOT NULL,
        `Gross` decimal(18,2) NOT NULL,
        `Tax` decimal(18,2) NOT NULL,
        `Net` decimal(18,2) NOT NULL,
        `TaxLabel` longtext CHARACTER SET utf8mb4 NOT NULL,
        `LinesJson` longtext CHARACTER SET utf8mb4 NOT NULL,
        `ApprovedById` char(36) COLLATE ascii_general_ci NULL,
        `ApprovedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `ApprovedAt` datetime(6) NOT NULL,
        `ApprovalNote` longtext CHARACTER SET utf8mb4 NOT NULL,
        `PaidBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `PaidAt` datetime(6) NULL,
        `PaidOn` datetime(6) NULL,
        `PaymentNote` longtext CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_PayrollPayments` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215070938_AddPayrollPaymentsAndRevenue') THEN

    CREATE TABLE `RevenueEntries` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `Year` int NOT NULL,
        `Month` int NOT NULL,
        `ClassroomId` char(36) COLLATE ascii_general_ci NULL,
        `Amount` decimal(18,2) NOT NULL,
        `Note` longtext CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_RevenueEntries` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215070938_AddPayrollPaymentsAndRevenue') THEN

    CREATE UNIQUE INDEX `IX_PayrollPayments_TeacherId_Year_Month` ON `PayrollPayments` (`TeacherId`, `Year`, `Month`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215070938_AddPayrollPaymentsAndRevenue') THEN

    CREATE INDEX `IX_PayrollPayments_Year_Month` ON `PayrollPayments` (`Year`, `Month`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215070938_AddPayrollPaymentsAndRevenue') THEN

    CREATE INDEX `IX_RevenueEntries_Year_Month` ON `RevenueEntries` (`Year`, `Month`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215070938_AddPayrollPaymentsAndRevenue') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261215070938_AddPayrollPaymentsAndRevenue', '8.0.16');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

