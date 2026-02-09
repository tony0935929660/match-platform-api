using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MatchPlatformApi.Models;

public class ScoreRecord
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "糾團 ID 為必填")]
    public int MatchId { get; set; }

    // [Required(ErrorMessage = "比賽日期為必填")]
    // public DateTime GameDate { get; set; } // 已移除比賽日期

    [Required(ErrorMessage = "隊伍 A 名稱為必填")]
    [StringLength(100, ErrorMessage = "隊伍名稱長度不可超過 100 字元")]
    public string TeamAName { get; set; } = string.Empty;

    [Required(ErrorMessage = "隊伍 B 名稱為必填")]
    [StringLength(100, ErrorMessage = "隊伍名稱長度不可超過 100 字元")]
    public string TeamBName { get; set; } = string.Empty;

    [Required(ErrorMessage = "隊伍 A 分數為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "分數必須大於或等於 0")]
    public int TeamAScore { get; set; }

    [Required(ErrorMessage = "隊伍 B 分數為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "分數必須大於或等於 0")]
    public int TeamBScore { get; set; }

    [ForeignKey("MatchId")]
    public virtual Match Match { get; set; } = null!;

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}