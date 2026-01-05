using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class GroupMember
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "球團 ID 為必填")]
    public int GroupId { get; set; }

    [Required(ErrorMessage = "使用者 ID 為必填")]
    public int UserId { get; set; }

    [Required(ErrorMessage = "角色為必填")]
    public GroupRole Role { get; set; } = GroupRole.Member;

    [Required(ErrorMessage = "加入時間為必填")]
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("GroupId")]
    public Group? Group { get; set; }

    [ForeignKey("UserId")]
    public User? User { get; set; }
}
