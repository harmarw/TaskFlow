using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskSubmissionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GithubLink",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubmissionDescription",
                table: "Items",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GithubLink",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "SubmissionDescription",
                table: "Items");
        }
    }
}
