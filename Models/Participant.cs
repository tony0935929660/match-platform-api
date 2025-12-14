using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class Participant
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "比賽 ID 為必填")]
    public int MatchId { get; set; }

    [Required(ErrorMessage = "使用者 ID 為必填")]
    public int UserId { get; set; }

    [Required(ErrorMessage = "角色為必填")]
    public Role Role { get; set; }

    [ForeignKey("MatchId")]
    public virtual Match Match { get; set; } = null!;

    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}