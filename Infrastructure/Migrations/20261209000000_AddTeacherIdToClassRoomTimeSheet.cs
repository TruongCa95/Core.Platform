using Infrastructure.Database;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Records the teacher who actually taught a session (substitute teaching).
    /// NULL keeps the previous behaviour: the class's own teacher.
    /// </summary>
    [DbContext(typeof(MySqlDBContext))]
    [Migration("20261209000000_AddTeacherIdToClassRoomTimeSheet")]
    public partial class AddTeacherIdToClassRoomTimeSheet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TeacherId",
                table: "ClassRoomTimeSheets",
                type: "char(36)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassRoomTimeSheets_TeacherId",
                table: "ClassRoomTimeSheets",
                column: "TeacherId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassRoomTimeSheets_TeacherId",
                table: "ClassRoomTimeSheets");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ClassRoomTimeSheets");
        }
    }
}
