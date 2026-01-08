using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MatchPlatformApi.Models;

public class GroupInviteLink
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "球團 ID 為必填")]
    public int GroupId { get; set; }

    [Required(ErrorMessage = "邀請碼為必填")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "邀請碼必須為 8 碼")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "過期時間為必填")]
    public DateTime ExpiresAt { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "最大使用次數必須大於 0")]
    public int? MaxUses { get; set; }  // null = 無限制

    [Required(ErrorMessage = "已使用次數為必填")]
    public int UsedCount { get; set; } = 0;

    [Required(ErrorMessage = "啟用狀態為必填")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "創建者 ID 為必填")]
    public int CreatedByUserId { get; set; }

    [StringLength(200, ErrorMessage = "備註不可超過 200 字元")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("GroupId")]
    public Group? Group { get; set; }

    [ForeignKey("CreatedByUserId")]
    public User? CreatedByUser { get; set; }

    // Helper methods
    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;

    public bool IsMaxUsesReached() => MaxUses.HasValue && UsedCount >= MaxUses.Value;

    public bool IsValid() => IsActive && !IsExpired() && !IsMaxUsesReached();
}
