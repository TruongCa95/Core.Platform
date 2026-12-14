-- Restores the pay level of PAST sessions for a class whose level was already changed
-- (before the "freeze level" fix existed, those sessions were re-priced with the new level).
-- It sets ClassRoomTimeSheets.Level = the OLD level for every session dated BEFORE the level-up date.
-- Sessions on/after that date stay NULL = follow the class's current level.
--
-- Level values: see LevelEnums (the same numbers as Salaries.Level / ClassRooms.Level).
-- Run the numbered steps one at a time, in the SAME connection/session (@variables are session-scoped).
-- Nothing is changed until step 3.
-- Requires the AddLevelToClassRoomTimeSheet migration to be applied first.

SET @class_code := 'CHANGE_ME';        -- ClassRooms.ClassCode of the class that levelled up
SET @old_level  := 1;                  -- level the class had BEFORE levelling up
SET @level_up   := '2026-09-01';       -- first day the NEW level applies (sessions before this keep @old_level)

-- 1) Preview: current level of the class and how many sessions will be frozen.
SELECT c.Id, c.ClassCode, c.`Level` AS current_level,
       SUM(ts.`Date` <  @level_up AND r.`Level` IS NULL) AS rows_to_update,
       SUM(ts.`Date` <  @level_up AND r.`Level` IS NOT NULL) AS rows_already_frozen,
       SUM(ts.`Date` >= @level_up) AS rows_left_alone
FROM ClassRooms c
JOIN ClassRoomTimeSheets r ON r.ClassRoomId = c.Id
JOIN TimeSheets ts ON ts.Id = r.TimeSheetId
WHERE c.ClassCode = @class_code
GROUP BY c.Id, c.ClassCode, c.`Level`;

-- 2) Backup (id -> old value). Keep this table until you are happy with the result.
CREATE TABLE IF NOT EXISTS ClassRoomTimeSheets_Level_backup AS
SELECT Id, `Level` FROM ClassRoomTimeSheets;

-- 3) Freeze the old level on past sessions only.
START TRANSACTION;

UPDATE ClassRoomTimeSheets r
JOIN TimeSheets ts ON ts.Id = r.TimeSheetId
JOIN ClassRooms c  ON c.Id  = r.ClassRoomId
SET r.`Level` = @old_level
WHERE c.ClassCode = @class_code
  AND r.`Level` IS NULL
  AND ts.`Date` < @level_up;

SELECT ROW_COUNT() AS rows_updated;

-- Check the result, then COMMIT; or ROLLBACK; if it is not what you expected.
COMMIT;

-- 4) Rollback after commit (restores the old values from the backup):
-- UPDATE ClassRoomTimeSheets t
-- JOIN ClassRoomTimeSheets_Level_backup b ON b.Id = t.Id
-- SET t.`Level` = b.`Level`;
-- DROP TABLE ClassRoomTimeSheets_Level_backup;
