using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoftwareReleaseVersion.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectNameToRelease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProjectName",
                table: "Releases",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProjectName",
                table: "ReleaseHistories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProjectName",
                table: "Releases");

            migrationBuilder.DropColumn(
                name: "ProjectName",
                table: "ReleaseHistories");
        }
    }
}
