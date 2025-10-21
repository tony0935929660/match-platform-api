using System.ComponentModel.DataAnnotations;
using MatchPlatformApi.Models;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.DTOs;

public record CreateMatchRequest(
    [Required][StringLength(100)] string Court,
    [Required] Area Area,
    [Required][StringLength(255)] string Address,
    [Required] DateTime DateTime,
    [Required][Range(0, double.MaxValue)] decimal Price,
    [Required][Range(0, double.MaxValue)] decimal PricePerPeople,
    [StringLength(500)] string? Remark = null
);

public record UpdateMatchRequest(
    [StringLength(100)] string? Court,
    Area? Area,
    [StringLength(255)] string? Address,
    DateTime? DateTime,
    [Range(0, double.MaxValue)] decimal? Price,
    [Range(0, double.MaxValue)] decimal? PricePerPeople,
    [StringLength(500)] string? Remark
);

public record MatchResponse(
    int Id,
    string Court,
    Area Area,
    string Address,
    DateTime DateTime,
    decimal Price,
    decimal PricePerPeople,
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
    decimal Price,
    decimal PricePerPeople,
    DateTime CreatedAt
);
