using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaseGross",
                table: "PayrollPayments",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseTax",
                table: "PayrollPayments",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidGross",
                table: "PayrollPayments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidNet",
                table: "PayrollPayments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidTax",
                table: "PayrollPayments",
                type: "decimal(18,2)",
                nullable: true);

            // Pay approved before adjustments existed had none: what was approved is the timesheet pay, and what was
            // paid (Status 2 = Paid) is what was approved.
            migrationBuilder.Sql("UPDATE `PayrollPayments` SET `BaseGross` = `Gross`, `BaseTax` = `Tax`;");
            migrationBuilder.Sql(
                "UPDATE `PayrollPayments` SET `PaidGross` = `Gross`, `PaidTax` = `Tax`, `PaidNet` = `Net` " +
                "WHERE `Status` = 2 AND `PaidNet` IS NULL;");

            migrationBuilder.CreateTable(
                name: "PayrollAdjustments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    PaymentId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    TeacherId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Target = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedBy = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    UpdatedBy = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedDate = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollAdjustments", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollAdjustments_PaymentId",
                table: "PayrollAdjustments",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollAdjustments_TeacherId_Year_Month",
                table: "PayrollAdjustments",
                columns: new[] { "TeacherId", "Year", "Month" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayrollAdjustments");

            migrationBuilder.DropColumn(
                name: "BaseGross",
                table: "PayrollPayments");

            migrationBuilder.DropColumn(
                name: "BaseTax",
                table: "PayrollPayments");

            migrationBuilder.DropColumn(
                name: "PaidGross",
                table: "PayrollPayments");

            migrationBuilder.DropColumn(
                name: "PaidNet",
                table: "PayrollPayments");

            migrationBuilder.DropColumn(
                name: "PaidTax",
                table: "PayrollPayments");
        }
    }
}
