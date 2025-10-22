using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddModeratorReviewFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ModeratorComment",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedById",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Items_ReviewedById",
                table: "Items",
                column: "ReviewedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Items_AspNetUsers_ReviewedById",
                table: "Items",
                column: "ReviewedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Items_AspNetUsers_ReviewedById",
                table: "Items");

            migrationBuilder.DropIndex(
                name: "IX_Items_ReviewedById",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "ModeratorComment",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "ReviewedById",
                table: "Items");
        }
    }
}
