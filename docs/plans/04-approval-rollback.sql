-- Rollback of 20261224052634_AddApproval and 20261224080621_AddApprovalShadowRuns (Approval Management V1, docs/architecture/approval-management-v1/).
-- What:  drops the 10 approval tables and removes the migration history row. It REFUSES (error) when any of them holds a row,
--        so no approval history is lost by accident; empty them deliberately first if you really mean to.
-- Run on: the business database `timesheet`. Re-runnable: yes (guarded).
-- Before: SELECT (SELECT COUNT(*) FROM `ApprovalInstances`) AS instances, (SELECT COUNT(*) FROM `ApprovalDefinitions`) AS definitions,
--                (SELECT COUNT(*) FROM `ApprovalProcessSettings`) AS settings, (SELECT COUNT(*) FROM `ApprovalActions`) AS actions;
-- After:  SELECT MigrationId FROM `__EFMigrationsHistory` WHERE MigrationId LIKE '%AddApproval';   -- no row
DROP PROCEDURE IF EXISTS RollbackApproval;
DELIMITER //
CREATE PROCEDURE RollbackApproval()
BEGIN
    DECLARE total BIGINT DEFAULT 0;
    IF EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ApprovalActions') THEN
        SELECT (SELECT COUNT(*) FROM `ApprovalActions`) + (SELECT COUNT(*) FROM `ApprovalTaskCandidates`) + (SELECT COUNT(*) FROM `ApprovalTasks`)
             + (SELECT COUNT(*) FROM `ApprovalInstanceUnits`) + (SELECT COUNT(*) FROM `ApprovalInstances`) + (SELECT COUNT(*) FROM `ApprovalLevels`)
             + (SELECT COUNT(*) FROM `ApprovalDefinitionVersions`) + (SELECT COUNT(*) FROM `ApprovalDefinitions`) + (SELECT COUNT(*) FROM `ApprovalProcessSettings`) + (SELECT COUNT(*) FROM `ApprovalShadowRuns`)
          INTO total;
        IF total > 0 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Approval tables are not empty; rollback refused.';
        END IF;
        DROP TABLE `ApprovalShadowRuns`;
        DROP TABLE `ApprovalActions`;
        DROP TABLE `ApprovalTaskCandidates`;
        DROP TABLE `ApprovalTasks`;
        DROP TABLE `ApprovalInstanceUnits`;
        DROP TABLE `ApprovalInstances`;
        DROP TABLE `ApprovalLevels`;
        DROP TABLE `ApprovalDefinitionVersions`;
        DROP TABLE `ApprovalDefinitions`;
        DROP TABLE `ApprovalProcessSettings`;
    END IF;
    DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` IN ('20261224080621_AddApprovalShadowRuns', '20261224052634_AddApproval');
END //
DELIMITER ;
CALL RollbackApproval();
DROP PROCEDURE RollbackApproval;
