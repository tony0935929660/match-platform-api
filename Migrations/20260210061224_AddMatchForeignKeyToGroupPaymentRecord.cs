using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchForeignKeyToGroupPaymentRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_GroupPaymentRecords_MatchId",
                table: "GroupPaymentRecords",
                column: "MatchId");

            migrationBuilder.AddForeignKey(
                name: "FK_GroupPaymentRecords_Matches_MatchId",
                table: "GroupPaymentRecords",
                column: "MatchId",
                principalTable: "Matches",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GroupPaymentRecords_Matches_MatchId",
                table: "GroupPaymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_GroupPaymentRecords_MatchId",
                table: "GroupPaymentRecords");
        }
    }
}
