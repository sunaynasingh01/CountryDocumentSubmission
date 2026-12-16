using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CountryDocument.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddApprovedSnapshotId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApprovedVersionNumber",
                table: "Submissions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSnapShots_UploadedByUserId",
                table: "DocumentSnapShots",
                column: "UploadedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentSnapShots_Users_UploadedByUserId",
                table: "DocumentSnapShots",
                column: "UploadedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentSnapShots_Users_UploadedByUserId",
                table: "DocumentSnapShots");

            migrationBuilder.DropIndex(
                name: "IX_DocumentSnapShots_UploadedByUserId",
                table: "DocumentSnapShots");

            migrationBuilder.DropColumn(
                name: "ApprovedVersionNumber",
                table: "Submissions");
        }
    }
}
