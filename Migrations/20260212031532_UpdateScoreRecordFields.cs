using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class UpdateScoreRecordFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TeamAName",
                table: "ScoreRecords");

            migrationBuilder.DropColumn(
                name: "TeamBName",
                table: "ScoreRecords");

            migrationBuilder.RenameColumn(
                name: "TeamBScore",
                table: "ScoreRecords",
                newName: "TeamHomeScore");

            migrationBuilder.RenameColumn(
                name: "TeamAScore",
                table: "ScoreRecords",
                newName: "TeamGuestScore");

            migrationBuilder.AddColumn<string>(
                name: "TeamGuestPlayers",
                table: "ScoreRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TeamHomePlayers",
                table: "ScoreRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TeamGuestPlayers",
                table: "ScoreRecords");

            migrationBuilder.DropColumn(
                name: "TeamHomePlayers",
                table: "ScoreRecords");

            migrationBuilder.RenameColumn(
                name: "TeamHomeScore",
                table: "ScoreRecords",
                newName: "TeamBScore");

            migrationBuilder.RenameColumn(
                name: "TeamGuestScore",
                table: "ScoreRecords",
                newName: "TeamAScore");

            migrationBuilder.AddColumn<string>(
                name: "TeamAName",
                table: "ScoreRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TeamBName",
                table: "ScoreRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }
    }
}
