using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchPlatformApi.Migrations
{
    /// <inheritdoc />
    public partial class RenameNameToLineNameAndAddNewName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. 添加新的 LineName 欄位
            migrationBuilder.AddColumn<string>(
                name: "LineName",
                table: "Users",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // 2. 複製現有 Name 資料到 LineName
            migrationBuilder.Sql("UPDATE Users SET LineName = Name WHERE Name IS NOT NULL");

            // 3. 清空 Name 欄位（準備作為用戶自定義名稱）
            migrationBuilder.Sql("UPDATE Users SET Name = LineName WHERE Name IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 回滾時移除 LineName 欄位
            migrationBuilder.DropColumn(
                name: "LineName",
                table: "Users");
        }
    }
}
