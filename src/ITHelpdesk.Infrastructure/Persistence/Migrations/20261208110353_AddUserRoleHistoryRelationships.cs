using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpdesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRoleHistoryRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_UserRoleHistories_ChangedAtUtc",
                table: "UserRoleHistories",
                column: "ChangedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoleHistories_ChangedByUserId",
                table: "UserRoleHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoleHistories_TargetUserId",
                table: "UserRoleHistories",
                column: "TargetUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRoleHistories_AspNetUsers_ChangedByUserId",
                table: "UserRoleHistories",
                column: "ChangedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserRoleHistories_AspNetUsers_TargetUserId",
                table: "UserRoleHistories",
                column: "TargetUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserRoleHistories_AspNetUsers_ChangedByUserId",
                table: "UserRoleHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_UserRoleHistories_AspNetUsers_TargetUserId",
                table: "UserRoleHistories");

            migrationBuilder.DropIndex(
                name: "IX_UserRoleHistories_ChangedAtUtc",
                table: "UserRoleHistories");

            migrationBuilder.DropIndex(
                name: "IX_UserRoleHistories_ChangedByUserId",
                table: "UserRoleHistories");

            migrationBuilder.DropIndex(
                name: "IX_UserRoleHistories_TargetUserId",
                table: "UserRoleHistories");
        }
    }
}
