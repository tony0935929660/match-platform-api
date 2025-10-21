using System.ComponentModel.DataAnnotations;

namespace MatchPlatformApi.DTOs;

public record UpdateUserRequest(
    [StringLength(100)] string? Nickname,
    [StringLength(100)] string? Name,
    [StringLength(20)][Phone] string? Phone,
    [StringLength(255)][EmailAddress] string? Email
);

public record UserResponse(
    int Id,
    string LineId,
    string Nickname,
    string? Name,
    string? Phone,
    string? Email,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
