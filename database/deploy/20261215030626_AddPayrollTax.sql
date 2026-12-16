START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    CREATE TABLE `TaxContractTypes` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `Code` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
        `Name` longtext CHARACTER SET utf8mb4 NOT NULL,
        `Description` longtext CHARACTER SET utf8mb4 NOT NULL,
        `IsDefault` tinyint(1) NOT NULL,
        `DisplayOrder` int NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_TaxContractTypes` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    CREATE TABLE `TaxRules` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `ContractTypeId` char(36) COLLATE ascii_general_ci NOT NULL,
        `EffectiveYear` int NOT NULL,
        `EffectiveMonth` int NOT NULL,
        `Method` int NOT NULL,
        `Rate` decimal(9,6) NOT NULL,
        `Threshold` decimal(18,2) NULL,
        `PersonalDeduction` decimal(18,2) NOT NULL,
        `DependentDeduction` decimal(18,2) NOT NULL,
        `BracketsJson` longtext CHARACTER SET utf8mb4 NOT NULL,
        `Note` longtext CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_TaxRules` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    CREATE TABLE `TeacherTaxProfiles` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `TeacherId` char(36) COLLATE ascii_general_ci NOT NULL,
        `ContractTypeId` char(36) COLLATE ascii_general_ci NOT NULL,
        `Dependents` int NOT NULL,
        `EffectiveYear` int NOT NULL,
        `EffectiveMonth` int NOT NULL,
        `Note` longtext CHARACTER SET utf8mb4 NOT NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `UpdatedBy` longtext CHARACTER SET utf8mb4 NOT NULL,
        `CreatedDate` datetime(6) NOT NULL,
        `UpdatedDate` datetime(6) NOT NULL,
        CONSTRAINT `PK_TeacherTaxProfiles` PRIMARY KEY (`Id`)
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
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    INSERT INTO `TaxContractTypes` (`Id`, `Code`, `CreatedBy`, `CreatedDate`, `Description`, `DisplayOrder`, `IsActive`, `IsDefault`, `Name`, `UpdatedBy`, `UpdatedDate`)
    VALUES ('00000000-0000-0000-0000-00000000a001', 'DEFAULT', '', TIMESTAMP '2026-12-15 00:00:00', 'Áp dụng cho giáo viên chưa được gán loại hợp đồng.', 0, TRUE, TRUE, 'Mặc định', '', TIMESTAMP '2026-12-15 00:00:00');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    INSERT INTO `TaxRules` (`Id`, `BracketsJson`, `ContractTypeId`, `CreatedBy`, `CreatedDate`, `DependentDeduction`, `EffectiveMonth`, `EffectiveYear`, `IsActive`, `Method`, `Note`, `PersonalDeduction`, `Rate`, `Threshold`, `UpdatedBy`, `UpdatedDate`)
    VALUES ('00000000-0000-0000-0000-00000000a101', '[]', '00000000-0000-0000-0000-00000000a001', '', TIMESTAMP '2026-12-15 00:00:00', 0.0, 1, 2000, TRUE, 0, 'Tỷ lệ 2% trước đây được ghi cứng trong code.', 0.0, 0.02, NULL, '', TIMESTAMP '2026-12-15 00:00:00');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    CREATE UNIQUE INDEX `IX_TaxContractTypes_Code` ON `TaxContractTypes` (`Code`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    CREATE UNIQUE INDEX `IX_TaxRules_ContractTypeId_EffectiveYear_EffectiveMonth` ON `TaxRules` (`ContractTypeId`, `EffectiveYear`, `EffectiveMonth`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    CREATE UNIQUE INDEX `IX_TeacherTaxProfiles_TeacherId_EffectiveYear_EffectiveMonth` ON `TeacherTaxProfiles` (`TeacherId`, `EffectiveYear`, `EffectiveMonth`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261215030626_AddPayrollTax') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261215030626_AddPayrollTax', '8.0.16');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

