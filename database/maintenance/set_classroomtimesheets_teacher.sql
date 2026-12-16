-- Attributes all EXISTING (past and today's) timesheet sessions to one teacher by setting
-- ClassRoomTimeSheets.TeacherId (the teacher who actually taught the session).
-- Sessions dated in the future are left untouched (NULL = the class's own teacher), so sessions
-- that others will teach from now on are not overwritten.
--
-- Run the numbered steps one at a time, in the SAME connection/session (the @variables below are
-- session-scoped). Nothing is changed until step 3.
-- Requires the AddTeacherIdToClassRoomTimeSheet migration to be applied first.

SET @new_teacher := '3fa283d0-872e-4712-9d3a-9e997049f32e';

-- 1) Preview: rows that will change vs rows left alone.
SELECT SUM(ts.`Date` <  DATE_ADD(CURDATE(), INTERVAL 1 DAY)) AS rows_to_update,
       SUM(ts.`Date` >= DATE_ADD(CURDATE(), INTERVAL 1 DAY)) AS future_rows_left_alone,
       SUM(r.TeacherId IS NOT NULL)                          AS rows_already_with_a_teacher
FROM ClassRoomTimeSheets r
JOIN TimeSheets ts ON ts.Id = r.TimeSheetId;

-- 2) Backup (id -> old value). Keep this table until you are happy with the result.
CREATE TABLE ClassRoomTimeSheets_TeacherId_backup AS
SELECT Id, TeacherId FROM ClassRoomTimeSheets;

-- 3) Update past and today's sessions.
START TRANSACTION;

UPDATE ClassRoomTimeSheets r
JOIN TimeSheets ts ON ts.Id = r.TimeSheetId
SET r.TeacherId = @new_teacher
WHERE ts.`Date` < DATE_ADD(CURDATE(), INTERVAL 1 DAY);

SELECT ROW_COUNT() AS rows_updated;

-- Check the result, then COMMIT; or ROLLBACK; if it is not what you expected.
COMMIT;

-- 4) Rollback after commit (restores the old values from the backup):
-- UPDATE ClassRoomTimeSheets t
-- JOIN ClassRoomTimeSheets_TeacherId_backup b ON b.Id = t.Id
-- SET t.TeacherId = b.TeacherId;
-- DROP TABLE ClassRoomTimeSheets_TeacherId_backup;
