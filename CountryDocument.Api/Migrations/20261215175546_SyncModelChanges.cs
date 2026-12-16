using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CountryDocument.Api.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Distributions_Countries_CountryId",
                table: "Distributions");

            migrationBuilder.DropIndex(
                name: "IX_Distributions_CountryId",
                table: "Distributions");

            migrationBuilder.DropColumn(
                name: "CountryId",
                table: "Distributions");

            migrationBuilder.DropColumn(
                name: "Remarks",
                table: "Distributions");

            migrationBuilder.AddColumn<string>(
                name: "RecipientName",
                table: "Distributions",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecipientName",
                table: "Distributions");

            migrationBuilder.AddColumn<int>(
                name: "CountryId",
                table: "Distributions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Remarks",
                table: "Distributions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Distributions_CountryId",
                table: "Distributions",
                column: "CountryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Distributions_Countries_CountryId",
                table: "Distributions",
                column: "CountryId",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
