using MatchPlatformApi.Enums;
using System.ComponentModel.DataAnnotations;

namespace MatchPlatformApi.DTOs;

#region Group CRUD DTOs

public record CreateGroupRequest
{
    [Required(ErrorMessage = "球團名稱為必填")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "球團名稱長度必須在 1-100 字元之間")]
    public required string Name { get; init; }

    [Required(ErrorMessage = "運動類型為必填")]
    public required Sport Sport { get; init; }

    [StringLength(1000, ErrorMessage = "描述不可超過 1000 字元")]
    public string? Description { get; init; }

    [StringLength(100, ErrorMessage = "場地名稱不可超過 100 字元")]
    public string? Court { get; init; }

    [StringLength(255, ErrorMessage = "地址不可超過 255 字元")]
    public string? Address { get; init; }

    [Phone(ErrorMessage = "電話格式不正確")]
    [StringLength(20, ErrorMessage = "電話長度不可超過 20 字元")]
    public string? Phone { get; init; }

    [EmailAddress(ErrorMessage = "Email 格式不正確")]
    [StringLength(100, ErrorMessage = "Email 不可超過 100 字元")]
    public string? Email { get; init; }

    [Url(ErrorMessage = "網址格式不正確")]
    [StringLength(500, ErrorMessage = "網址不可超過 500 字元")]
    public string? WebsiteUrl { get; init; }
}

public record UpdateGroupRequest
{
    [Required(ErrorMessage = "球團名稱為必填")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "球團名稱長度必須在 1-100 字元之間")]
    public required string Name { get; init; }

    [Required(ErrorMessage = "運動類型為必填")]
    public required Sport Sport { get; init; }

    [StringLength(1000, ErrorMessage = "描述不可超過 1000 字元")]
    public string? Description { get; init; }

    [StringLength(100, ErrorMessage = "場地名稱不可超過 100 字元")]
    public string? Court { get; init; }

    [StringLength(255, ErrorMessage = "地址不可超過 255 字元")]
    public string? Address { get; init; }

    [Phone(ErrorMessage = "電話格式不正確")]
    [StringLength(20, ErrorMessage = "電話長度不可超過 20 字元")]
    public string? Phone { get; init; }

    [EmailAddress(ErrorMessage = "Email 格式不正確")]
    [StringLength(100, ErrorMessage = "Email 不可超過 100 字元")]
    public string? Email { get; init; }

    [Url(ErrorMessage = "網址格式不正確")]
    [StringLength(500, ErrorMessage = "網址不可超過 500 字元")]
    public string? WebsiteUrl { get; init; }
}

public record GroupResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string PublicId { get; init; } = string.Empty;
    public Sport Sport { get; init; }
    public string? Description { get; init; }
    public string? Court { get; init; }
    public string? Address { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? WebsiteUrl { get; init; }
    public int MemberCount { get; init; }
    public GroupRole? MyRole { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public record GroupListItemResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public Sport Sport { get; init; }
    public string? Description { get; init; }
    public int MemberCount { get; init; }
    public GroupRole? MyRole { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record GroupRankItemResponse
{
    public int Rank { get; init; }
    public int UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string PublicId { get; init; } = string.Empty;
    public int Wins { get; init; }
    public int Losses { get; init; }
    public double WinRate { get; init; }
}

public record GroupRankResponse
{
    public int GroupId { get; init; }
    public int Year { get; init; }
    public int Month { get; init; }
    public int ScoreRecordCount { get; init; }
    public List<GroupRankItemResponse> Rankings { get; init; } = new();
}

#endregion

#region Member Management DTOs

public record InviteMemberRequest
{
    [Required(ErrorMessage = "使用者 Public ID 為必填")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "使用者 Public ID 必須為 8 碼")]
    public required string UserPublicId { get; init; }
}

public record UpdateMemberRoleRequest
{
    [Required(ErrorMessage = "角色為必填")]
    public required GroupRole Role { get; init; }
}

public record GroupMemberResponse
{
    public int UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string? LineName { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public GroupRole Role { get; init; }
    public DateTime JoinedAt { get; init; }
}

#endregion

#region Invite Link DTOs

public record CreateInviteLinkRequest
{
    [Required(ErrorMessage = "過期時間為必填")]
    public required DateTime ExpiresAt { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "最大使用次數必須大於 0")]
    public int? MaxUses { get; init; }  // null = 無限制

    [StringLength(200, ErrorMessage = "備註不可超過 200 字元")]
    public string? Note { get; init; }
}

public record JoinByInviteLinkRequest
{
    [Required(ErrorMessage = "邀請碼為必填")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "邀請碼必須為 8 碼")]
    public required string InviteCode { get; init; }
}

public record InviteLinkResponse
{
    public int Id { get; init; }
    public int GroupId { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public int? MaxUses { get; init; }
    public int UsedCount { get; init; }
    public bool IsActive { get; init; }
    public bool IsExpired { get; init; }
    public bool IsMaxUsesReached { get; init; }
    public bool IsValid { get; init; }
    public string? Note { get; init; }
    public int CreatedByUserId { get; init; }
    public string CreatedByUserName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

#endregion
