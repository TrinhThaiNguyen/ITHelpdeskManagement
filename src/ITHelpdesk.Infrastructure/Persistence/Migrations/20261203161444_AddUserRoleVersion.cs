using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpdesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRoleVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RoleVersion",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RoleVersion",
                table: "AspNetUsers");
        }
    }
}
