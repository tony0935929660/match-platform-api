using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMatchModelStructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PricePerPeople",
                table: "Matches");

            migrationBuilder.AlterColumn<int>(
                name: "Price",
                table: "Matches",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)");

            migrationBuilder.AddColumn<float>(
                name: "MaxGrade",
                table: "Matches",
                type: "real",
                nullable: true);

            migrationBuilder.AddColumn<float>(
                name: "MinGrade",
                table: "Matches",
                type: "real",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequiredPeople",
                table: "Matches",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxGrade",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "MinGrade",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "RequiredPeople",
                table: "Matches");

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "Matches",
                type: "decimal(10,2)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<decimal>(
                name: "PricePerPeople",
                table: "Matches",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
