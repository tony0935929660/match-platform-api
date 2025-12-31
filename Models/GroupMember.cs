using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

/// <summary>
/// 球團成員關聯表
/// </summary>
public class GroupMember
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// 球團 ID
    /// </summary>
    [Required(ErrorMessage = "球團 ID 為必填")]
    public int GroupId { get; set; }

    /// <summary>
    /// 使用者 ID
    /// </summary>
    [Required(ErrorMessage = "使用者 ID 為必填")]
    public int UserId { get; set; }

    /// <summary>
    /// 在該球團的角色
    /// </summary>
    [Required(ErrorMessage = "角色為必填")]
    public GroupRole Role { get; set; } = GroupRole.Member;

    /// <summary>
    /// 加入時間
    /// </summary>
    [Required(ErrorMessage = "加入時間為必填")]
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 更新時間
    /// </summary>
    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("GroupId")]
    public Group? Group { get; set; }

    [ForeignKey("UserId")]
    public User? User { get; set; }
}
