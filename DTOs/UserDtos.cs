using System.ComponentModel.DataAnnotations;

namespace MatchPlatformApi.DTOs;

public record UpdateUserRequest(
    [StringLength(100)] string? Name,
    [StringLength(20)][Phone] string? Phone,
    [StringLength(255)][EmailAddress] string? Email
);

public record UpdateUserAdminRequest(
    [StringLength(100)] string? Name,
    [StringLength(20)][Phone] string? Phone,
    [StringLength(255)][EmailAddress] string? Email,
    bool? IsAdmin
);

public record UserResponse(
    int Id,
    string LineId,
    string? LineName,  // LINE 顯示名稱
    string? Name,      // 用戶自定義名稱
    string? Phone,
    string? Email,
    bool IsAdmin,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
