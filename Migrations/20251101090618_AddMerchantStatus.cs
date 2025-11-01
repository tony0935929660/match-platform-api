using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class AddMerchantStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReviewNote",
                table: "Merchants",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Merchants",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewNote",
                table: "Merchants");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Merchants");
        }
    }
}
