using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class AddIsGuestPlayerAllowedToMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsGuestPlayerAllowed",
                table: "Matches",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsGuestPlayerAllowed",
                table: "Matches");
        }
    }
}
