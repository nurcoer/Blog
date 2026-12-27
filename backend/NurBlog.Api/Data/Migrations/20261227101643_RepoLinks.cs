using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NurBlog.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RepoLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RepoUrl",
                table: "JobProjects",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepoUrl",
                table: "Entries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RepoUrl",
                table: "JobProjects");

            migrationBuilder.DropColumn(
                name: "RepoUrl",
                table: "Entries");
        }
    }
}
