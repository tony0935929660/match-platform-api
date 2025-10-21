using System.ComponentModel.DataAnnotations;
using MatchPlatformApi.Models;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.DTOs;

public record CreateMatchRequest(
    [Required][StringLength(100)] string Court,
    [Required] Area Area,
    [Required][StringLength(255)] string Address,
    [Required] DateTime DateTime,
    [Required][Range(0, int.MaxValue)] int Price,
    [Required][Range(1, 100)] int RequiredPeople,
    [Range(1.0, float.MaxValue)] float? MaxGrade = null,
    [Range(1.0, float.MaxValue)] float? MinGrade = null,
    [StringLength(500)] string? Remark = null
);

public record UpdateMatchRequest(
    [StringLength(100)] string? Court,
    Area? Area,
    [StringLength(255)] string? Address,
    DateTime? DateTime,
    [Range(0, int.MaxValue)] int? Price,
    [Range(1, 100)] int? RequiredPeople,
    [Range(1.0, float.MaxValue)] float? MaxGrade,
    [Range(1.0, float.MaxValue)] float? MinGrade,
    [StringLength(500)] string? Remark
);

public record MatchResponse(
    int Id,
    string Court,
    Area Area,
    string Address,
    DateTime DateTime,
    int Price,
    int RequiredPeople,
    float? MaxGrade,
    float? MinGrade,
    string? Remark,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record MatchListResponse(
    int Id,
    string Court,
    Area Area,
    string Address,
    DateTime DateTime,
    int Price,
    int RequiredPeople,
    float? MaxGrade,
    float? MinGrade,
    DateTime CreatedAt
);

public record ParticipantResponse(
    int Id,
    int UserId,
    string UserNickname,
    Role Role,
    DateTime CreatedAt
);

public record JoinMatchResponse(
    bool Success,
    string Message,
    Role Role,
    int CurrentParticipants,
    int RequiredPeople
);
