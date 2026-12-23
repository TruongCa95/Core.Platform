-- Attaches EXISTING classes and students to organization units (HR extension, Phase 1).
--
-- What: sets ClassRooms.OrgUnitId from a Location -> unit mapping that YOU fill in, then Students.OrgUnitId from the
--       classes they attend. Only rows with no unit yet are changed, so it can be run again.
-- Why:  a class or student without a unit is visible only to people who hold the permission tenant-wide
--       (docs/plans/01-center-rbac-plan.md, section 5). Nothing here guesses: a class whose Location is not in the
--       mapping stays unassigned and is listed.
-- Where: the `timesheet` database, AFTER the AddOrganizationUnits migration and AFTER the units exist (create the unit
--       types and units on the admin screen first; a unit may own data only if its type is marked so, decision D1-14).
--       Rehearse on a copy and take a backup first.
-- How:  run the numbered steps one at a time in the SAME connection (@variables and the temporary table are
--       session-scoped). Nothing is changed until step 4. Unit ids come from the admin screen (never typed from memory).
-- Re-runnable: yes. Verify: step 5 and step 6.

USE `timesheet`;

SET @tenant_id := '<TENANT_ID>';

-- 1) The Locations that exist, with how many classes each has. Fill the mapping in step 2 from this list.
SELECT `Location`, COUNT(*) AS classes
FROM `ClassRooms`
WHERE `TenantId` = @tenant_id AND `OrgUnitId` IS NULL
GROUP BY `Location`
ORDER BY classes DESC;

-- 2) The mapping: one row per Location -> the unit's id (as shown on the unit admin screen).
DROP TEMPORARY TABLE IF EXISTS `tmp_location_unit`;
CREATE TEMPORARY TABLE `tmp_location_unit` (
  `Location` longtext NOT NULL,
  `OrgUnitId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL
);
-- INSERT INTO `tmp_location_unit` (`Location`, `OrgUnitId`) VALUES
--   ('<Location as listed in step 1>', '<unit id>'),
--   ('<Another Location>', '<unit id>');

-- 3) Preview: classes that WOULD be assigned, and classes that stay unassigned (their Location is not mapped).
SELECT m.`OrgUnitId`, COUNT(*) AS classes_to_assign
FROM `ClassRooms` c JOIN `tmp_location_unit` m ON m.`Location` = c.`Location`
WHERE c.`TenantId` = @tenant_id AND c.`OrgUnitId` IS NULL
GROUP BY m.`OrgUnitId`;
SELECT c.`Id`, c.`ClassCode`, c.`Location`
FROM `ClassRooms` c LEFT JOIN `tmp_location_unit` m ON m.`Location` = c.`Location`
WHERE c.`TenantId` = @tenant_id AND c.`OrgUnitId` IS NULL AND m.`Location` IS NULL;

-- 4) Apply (one transaction).
START TRANSACTION;

UPDATE `ClassRooms` c
JOIN `tmp_location_unit` m ON m.`Location` = c.`Location`
SET c.`OrgUnitId` = m.`OrgUnitId`
WHERE c.`TenantId` = @tenant_id AND c.`OrgUnitId` IS NULL;

-- A student whose classes are all in ONE unit gets that unit. A student with classes in several units, or in none,
-- stays unassigned (step 6 lists them) for a person to decide.
UPDATE `Students` s
JOIN (
  SELECT sc.`StudentId`, MIN(c.`OrgUnitId`) AS unit_id
  FROM `StudentClasses` sc JOIN `ClassRooms` c ON c.`Id` = sc.`ClassId`
  WHERE sc.`TenantId` = @tenant_id AND sc.`IsActive` = 1 AND c.`OrgUnitId` IS NOT NULL
  GROUP BY sc.`StudentId`
  HAVING COUNT(DISTINCT c.`OrgUnitId`) = 1
) one_unit ON one_unit.`StudentId` = s.`Id`
SET s.`OrgUnitId` = one_unit.unit_id
WHERE s.`TenantId` = @tenant_id AND s.`OrgUnitId` IS NULL;

COMMIT;

-- 5) Check: classes per unit, and classes still without a unit.
SELECT `OrgUnitId`, COUNT(*) AS classes FROM `ClassRooms` WHERE `TenantId` = @tenant_id GROUP BY `OrgUnitId`;

-- 6) Students left for a person to decide (several units, or no class).
SELECT s.`Id`, s.`Name`
FROM `Students` s
WHERE s.`TenantId` = @tenant_id AND s.`OrgUnitId` IS NULL AND s.`IsActive` = 1;
