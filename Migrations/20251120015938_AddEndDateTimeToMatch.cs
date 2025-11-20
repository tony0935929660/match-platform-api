using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class AddEndDateTimeToMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 步驟1: 先新增可為 null 的 EndDateTime 欄位
            migrationBuilder.AddColumn<DateTime>(
                name: "EndDateTime",
                table: "Matches",
                type: "datetime2",
                nullable: true);
                
            // 步驟2: 為現有資料設定合理的預設值（開始時間 + 2小時）
            migrationBuilder.Sql(
                "UPDATE [Matches] SET [EndDateTime] = DATEADD(hour, 2, [DateTime]) WHERE [EndDateTime] IS NULL");
                
            // 步驟3: 將欄位設為不可為 null
            migrationBuilder.AlterColumn<DateTime>(
                name: "EndDateTime",
                table: "Matches",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndDateTime",
                table: "Matches");
        }
    }
}
