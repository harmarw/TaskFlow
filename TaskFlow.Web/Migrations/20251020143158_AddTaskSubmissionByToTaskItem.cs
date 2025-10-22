using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskSubmissionByToTaskItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SubmittedById",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Items_SubmittedById",
                table: "Items",
                column: "SubmittedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Items_AspNetUsers_SubmittedById",
                table: "Items",
                column: "SubmittedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Items_AspNetUsers_SubmittedById",
                table: "Items");

            migrationBuilder.DropIndex(
                name: "IX_Items_SubmittedById",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "SubmittedById",
                table: "Items");
        }
    }
}
