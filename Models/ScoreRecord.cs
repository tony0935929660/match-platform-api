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

    [Required(ErrorMessage = "隊伍 A 分數為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "分數必須大於或等於 0")]
    public int TeamHomeScore { get; set; }

    [Required(ErrorMessage = "隊伍 A 成員為必填")]
    public List<int> TeamHomePlayers { get; set; } = new List<int>();

    [Required(ErrorMessage = "隊伍 B 分數為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "分數必須大於或等於 0")]
    public int TeamGuestScore { get; set; }

    [Required(ErrorMessage = "隊伍 B 成員為必填")]
    public List<int> TeamGuestPlayers { get; set; } = new List<int>();

    [ForeignKey("MatchId")]
    public virtual Match Match { get; set; } = null!;

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}