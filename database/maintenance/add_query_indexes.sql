-- Query-performance indexes (mirrors HasIndex(...) in MySqlDBContext.OnModelCreating).
-- Applied manually on purpose: the EF model snapshot is behind the live schema
-- (timesheetschedules, ClassRooms.TeacherId, new KPI seed ids), so `migrations add`
-- would also try to re-create/delete those. Reconcile that first, then this script
-- can be replaced by a real migration.
-- Run once against the `TimeSheet` database. Each statement fails harmlessly with
-- "Duplicate key name" if the index already exists.

CREATE INDEX `IX_TimeSheets_Date`                 ON `TimeSheets` (`Date`);
CREATE INDEX `IX_ClassRooms_TeacherId`            ON `ClassRooms` (`TeacherId`);
CREATE INDEX `IX_timesheetschedules_ScheduledDate` ON `timesheetschedules` (`ScheduledDate`);
CREATE INDEX `IX_timesheetschedules_TeacherId`     ON `timesheetschedules` (`TeacherId`);
CREATE INDEX `IX_timesheetschedules_ClassroomId`   ON `timesheetschedules` (`ClassroomId`);
