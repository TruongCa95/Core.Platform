using Infrastructure.Database;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Freezes a session's class level so changing a class's level later does not re-price past sessions.
    /// NULL keeps the previous behaviour: follow the class's current level.
    /// </summary>
    [DbContext(typeof(MySqlDBContext))]
    [Migration("20261209010000_AddLevelToClassRoomTimeSheet")]
    public partial class AddLevelToClassRoomTimeSheet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "ClassRoomTimeSheets",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Level",
                table: "ClassRoomTimeSheets");
        }
    }
}
