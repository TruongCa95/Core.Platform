using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TimesheetPeriods_Year_Month",
                table: "TimesheetPeriods");

            migrationBuilder.DropIndex(
                name: "IX_TaxContractTypes_Code",
                table: "TaxContractTypes");

            // The seeded rows (KPI criteria and scale, the default tax type and rule) stay: they are the data of the
            // tenant that owns the existing data. The model no longer seeds them (every new tenant gets its own copy
            // from TenantDefaults), so the scaffolded DeleteData operations were removed on purpose.

            // The class code was unique across the whole database (a raw-SQL index of the schema reconciliation, not in
            // the model); it is now unique per tenant (IX_ClassRooms_TenantId_ClassCode below).
            migrationBuilder.Sql(
                "SET @drop_class_code_index = (SELECT IF(COUNT(*) > 0, 'ALTER TABLE `ClassRooms` DROP INDEX `ClassCode_UNIQUE`', 'DO 0') " +
                "FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND LOWER(TABLE_NAME) = 'classrooms' AND INDEX_NAME = 'ClassCode_UNIQUE');");
            migrationBuilder.Sql("PREPARE drop_class_code_stmt FROM @drop_class_code_index;");
            migrationBuilder.Sql("EXECUTE drop_class_code_stmt;");
            migrationBuilder.Sql("DEALLOCATE PREPARE drop_class_code_stmt;");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TimesheetSubmissions",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "timesheetschedules",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TimeSheets",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TimesheetReviews",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TimesheetPeriods",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TeacherTaxProfiles",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TeacherClassMonthlyKPIs",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TaxRules",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "TaxContractTypes",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Students",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "StudentClasses",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "SalaryRooms",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "RevenueEntries",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "PayrollPayments",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "PayrollAdjustments",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Notifications",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "KPIScales",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "KPICriterias",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "KpiChangeRequests",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "ClassRoomTimeSheets",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "ClassCode",
                table: "ClassRooms",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "ClassRooms",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "TenantId",
                table: "Announcements",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_TimesheetPeriods_TenantId_Year_Month",
                table: "TimesheetPeriods",
                columns: new[] { "TenantId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxContractTypes_TenantId_Code",
                table: "TaxContractTypes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassRooms_TenantId_ClassCode",
                table: "ClassRooms",
                columns: new[] { "TenantId", "ClassCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TimesheetPeriods_TenantId_Year_Month",
                table: "TimesheetPeriods");

            migrationBuilder.DropIndex(
                name: "IX_TaxContractTypes_TenantId_Code",
                table: "TaxContractTypes");

            migrationBuilder.DropIndex(
                name: "IX_ClassRooms_TenantId_ClassCode",
                table: "ClassRooms");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TimesheetSubmissions");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "timesheetschedules");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TimeSheets");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TimesheetReviews");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TimesheetPeriods");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TeacherTaxProfiles");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TeacherClassMonthlyKPIs");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TaxRules");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TaxContractTypes");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "StudentClasses");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "SalaryRooms");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "RevenueEntries");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "PayrollPayments");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "PayrollAdjustments");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "KPIScales");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "KPICriterias");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "KpiChangeRequests");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ClassRoomTimeSheets");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ClassRooms");

            migrationBuilder.AlterColumn<string>(
                name: "ClassCode",
                table: "ClassRooms",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "TenantId",
                table: "Announcements",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            // The seeded catalog rows were never deleted by Up, so nothing is inserted back here.
            migrationBuilder.Sql(
                "SET @add_class_code_index = (SELECT IF(COUNT(*) = 0, 'ALTER TABLE `ClassRooms` ADD UNIQUE INDEX `ClassCode_UNIQUE` (`ClassCode`)', 'DO 0') " +
                "FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND LOWER(TABLE_NAME) = 'classrooms' AND INDEX_NAME = 'ClassCode_UNIQUE');");
            migrationBuilder.Sql("PREPARE add_class_code_stmt FROM @add_class_code_index;");
            migrationBuilder.Sql("EXECUTE add_class_code_stmt;");
            migrationBuilder.Sql("DEALLOCATE PREPARE add_class_code_stmt;");

            migrationBuilder.CreateIndex(
                name: "IX_TimesheetPeriods_Year_Month",
                table: "TimesheetPeriods",
                columns: new[] { "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxContractTypes_Code",
                table: "TaxContractTypes",
                column: "Code",
                unique: true);
        }
    }
}
