using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoftwareReleaseVersion.Migrations
{
    /// <inheritdoc />
    public partial class AddRelease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                table: "Releases",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ActionType",
                table: "ReleaseHistories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ChangedBy",
                table: "ReleaseHistories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Comment",
                table: "ReleaseHistories",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                table: "Releases");

            migrationBuilder.DropColumn(
                name: "ActionType",
                table: "ReleaseHistories");

            migrationBuilder.DropColumn(
                name: "ChangedBy",
                table: "ReleaseHistories");

            migrationBuilder.DropColumn(
                name: "Comment",
                table: "ReleaseHistories");
        }
    }
}
