using Infrastructure.Database;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Phase F1: brings a database built from migrations to the live schema (the reference, assumption A9).
    /// These objects exist in the live database but were created outside the migrations, so a fresh database
    /// built from migrations lacked them and the application could not run against it.
    ///
    /// Every statement only creates what is missing, with the exact live definition, so on the live database this
    /// migration changes nothing. The EF model and snapshot are unchanged: where the model and the live schema
    /// disagree (see docs/reference/schema-reconciliation.md), the live schema wins here and the
    /// disagreement is left for an explicit, separately approved change.
    ///
    /// It never invents data: a NOT NULL column with no safe default is added only to an empty table; if the table
    /// already has rows, the migration aborts.
    /// </summary>
    [DbContext(typeof(MySqlDBContext))]
    [Migration("20261214000000_ReconcileLiveSchema")]
    public partial class ReconcileLiveSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ClassRooms.TeacherId: required, no safe default, so only on an empty table.
            AddColumnIfMissing(migrationBuilder, "ClassRooms", "TeacherId", "char(36) NOT NULL AFTER `NumberOfStudent`",
                requireEmptyTable: true);

            // ClassRooms.ClassCode: live is varchar(25) with a unique index; migrations created longtext.
            // Strict SQL mode makes this fail (not truncate) if existing values do not fit.
            RunIf(migrationBuilder,
                "EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() " +
                "AND LOWER(TABLE_NAME) = 'classrooms' AND COLUMN_NAME = 'ClassCode' AND DATA_TYPE = 'longtext')",
                "ALTER TABLE `ClassRooms` MODIFY COLUMN `ClassCode` varchar(25) NOT NULL");
            RunIf(migrationBuilder,
                "NOT EXISTS (SELECT 1 FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() " +
                "AND LOWER(TABLE_NAME) = 'classrooms' AND INDEX_NAME = 'ClassCode_UNIQUE')",
                "ALTER TABLE `ClassRooms` ADD UNIQUE INDEX `ClassCode_UNIQUE` (`ClassCode`)");

            AddColumnIfMissing(migrationBuilder, "StudentClasses", "TeacherId", "char(36) NULL AFTER `ClassId`");
            AddColumnIfMissing(migrationBuilder, "TimeSheets", "TeacherId", "char(36) NULL AFTER `Date`");
            AddColumnIfMissing(migrationBuilder, "TimeSheets", "Ki", "varchar(1) NULL DEFAULT 'B'");

            migrationBuilder.Sql(@"CREATE TABLE IF NOT EXISTS `TimesheetReviews` (
  `Id` char(36) NOT NULL,
  `StudentId` char(36) DEFAULT NULL,
  `TimesheetId` char(36) DEFAULT NULL,
  `Review` text NOT NULL,
  `Progress` decimal(5,2) DEFAULT NULL,
  `IsActive` tinyint(1) NOT NULL DEFAULT '1',
  `CreatedBy` varchar(255) NOT NULL DEFAULT '',
  `UpdatedBy` varchar(255) NOT NULL DEFAULT '',
  `CreatedDate` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `UpdatedDate` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;");

            migrationBuilder.Sql(@"CREATE TABLE IF NOT EXISTS `timesheetschedules` (
  `Id` char(36) NOT NULL,
  `ClassroomId` char(36) NOT NULL,
  `TeacherId` char(36) NOT NULL,
  `ScheduledDate` date NOT NULL,
  `StartTime` time NOT NULL,
  `EndTime` time NOT NULL,
  `RoomName` varchar(100) DEFAULT NULL,
  `Note` varchar(255) DEFAULT NULL,
  `Status` int DEFAULT '0',
  `IsActive` tinyint(1) DEFAULT '1',
  `CreatedDate` datetime DEFAULT CURRENT_TIMESTAMP,
  `CreatedBy` varchar(50) DEFAULT NULL,
  `UpdatedBy` varchar(50) DEFAULT NULL,
  `UpdatedDate` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty. On the live database these objects predate this migration and hold data;
            // dropping them on rollback would destroy it.
        }

        private static void AddColumnIfMissing(MigrationBuilder migrationBuilder, string table, string column,
            string definition, bool requireEmptyTable = false)
        {
            var missing = "NOT EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() " +
                          $"AND LOWER(TABLE_NAME) = LOWER('{table}') AND COLUMN_NAME = '{column}')";
            var alter = $"ALTER TABLE `{table}` ADD COLUMN `{column}` {definition}";
            if (!requireEmptyTable)
            {
                RunIf(migrationBuilder, missing, alter);
                return;
            }

            // Fails closed: on a populated table without the column, run a statement that errors with a message
            // naming the problem instead of filling the column with an invented value.
            var abort = $"SELECT * FROM `reconcile_abort__{table}_has_rows_but_no_{column}_column`";
            migrationBuilder.Sql(
                $"SET @reconcile_ddl := IF({missing}, " +
                $"IF(EXISTS (SELECT 1 FROM `{table}` LIMIT 1), '{abort}', '{alter.Replace("'", "''")}'), 'DO 0');");
            Execute(migrationBuilder);
        }

        private static void RunIf(MigrationBuilder migrationBuilder, string condition, string statement)
        {
            migrationBuilder.Sql($"SET @reconcile_ddl := IF({condition}, '{statement.Replace("'", "''")}', 'DO 0');");
            Execute(migrationBuilder);
        }

        private static void Execute(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("PREPARE reconcile_stmt FROM @reconcile_ddl;");
            migrationBuilder.Sql("EXECUTE reconcile_stmt;");
            migrationBuilder.Sql("DEALLOCATE PREPARE reconcile_stmt;");
        }
    }
}
