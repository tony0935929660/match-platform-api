using System.ComponentModel.DataAnnotations;
using MatchPlatformApi.Models;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.DTOs;

public record CreateMatchRequest(
    [Required][StringLength(100)] string Name,
    [Required][StringLength(100)] string Court,
    [Required] Area Area,
    [Required] Sport Sport,
    [Required][StringLength(255)] string Address,
    [Required] DateTime DateTime,
    [Required] DateTime EndDateTime,
    [Required][Range(0, int.MaxValue)] int Price,
    [Required] BillingUnit Unit,
    int? GroupId = null,
    [Range(1, 100)] int? RequiredPeople = null,
    [Range(1.0, float.MaxValue)] float? MaxGrade = null,
    [Range(1.0, float.MaxValue)] float? MinGrade = null,
    [StringLength(500)] string? Remark = null,
    bool? IsGuestPlayerAllowed = null,
    [Range(0, int.MaxValue)] int? GuestPlayerJoinBeforeStartMinutes = null,
    bool? IsScoreRecordEnabled = null
);

public record UpdateMatchRequest(
    [StringLength(100)] string? Name,
    [StringLength(100)] string? Court,
    Area? Area,
    Sport? Sport,
    [StringLength(255)] string? Address,
    DateTime? DateTime,
    DateTime? EndDateTime,
    [Range(0, int.MaxValue)] int? Price,
    BillingUnit? Unit,
    [Range(1, 100)] int? RequiredPeople,
    [Range(1.0, float.MaxValue)] float? MaxGrade,
    [Range(1.0, float.MaxValue)] float? MinGrade,
    [StringLength(500)] string? Remark,
    bool? IsGuestPlayerAllowed,
    [Range(0, int.MaxValue)] int? GuestPlayerJoinBeforeStartMinutes,
    bool? IsScoreRecordEnabled
);

public record MatchResponse(
    int Id,
    string Name,
    string Court,
    Area Area,
    Sport Sport,
    string Address,
    DateTime DateTime,
    DateTime EndDateTime,
    int Price,
    BillingUnit Unit,
    int? GroupId,
    string? GroupName,
    int? RequiredPeople,
    float? MaxGrade,
    float? MinGrade,
    string? Remark,
    bool? IsGuestPlayerAllowed,
    int? GuestPlayerJoinBeforeStartMinutes,
    bool? IsScoreRecordEnabled,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Role? UserRole = null,
    List<string>? Participants = null, // 新增欄位，預設為null
    int ParticipantCount = 0 // 新增欄位，預設為0
);

public record MatchListResponse(
    int Id,
    string Name,            // 0. 牌局名稱
    string Court,           // 1. 場地
    Area Area,              // 2. 地區
    Sport Sport,            // 3. 運動類型
    string Address,         // 4. 地址
    string Host,           // 5. 揪團人名字 (role=host)
    List<string> Participants, // 6. 參與者名字列表 (role=participant)
    float? MaxGrade,       // 7. 最高等級
    float? MinGrade,       // 8. 最低等級
    int Price,             // 9. 費用
    BillingUnit Unit,      // 10. 時間單位
    DateTime DateTime,     // 11. 開始時間
    DateTime EndDateTime,  // 12. 結束時間
    string? Remark,        // 13. 備註
    int? RequiredPeople,    // 14. 需要人數
    int? GroupId,          // 15. 球團 ID
    string? GroupName,     // 16. 球團名稱
    bool? IsGuestPlayerAllowed, // 17. 是否允許臨打
    int? GuestPlayerJoinBeforeStartMinutes, // 18. 臨打可提前加入分鐘數
    bool? IsScoreRecordEnabled, // 19. 是否啟用比分記錄
    Role? UserRole = null  // 20. 當前用戶在此牌局的角色
);

public record ParticipantResponse(
    int Id,
    int UserId,
    string Username,
    string? Phone,
    Role Role,
    DateTime CreatedAt
);

public record JoinMatchResponse(
    bool Success,
    string Message,
    Role Role,
    int CurrentParticipants,
    int? RequiredPeople
);
