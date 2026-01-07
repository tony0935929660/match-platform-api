using MatchPlatformApi.Enums;
using System.ComponentModel.DataAnnotations;

namespace MatchPlatformApi.Models;

public class Group
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "名稱長度必須在 1-100 字元之間")]
    public required string Name { get; set; }

    [Required]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "Public ID 必須為 6 碼")]
    public string PublicId { get; set; } = string.Empty;

    [Required]
    public required Sport Sport { get; set; }

    [StringLength(1000, ErrorMessage = "描述不可超過 1000 字元")]
    public string? Description { get; set; }

    [StringLength(100, ErrorMessage = "場地名稱不可超過 100 字元")]
    public string? Court { get; set; }

    [StringLength(255, ErrorMessage = "地址不可超過 255 字元")]
    public string? Address { get; set; }

    [Phone(ErrorMessage = "電話格式不正確")]
    [StringLength(20, ErrorMessage = "電話長度不可超過 20 字元")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "電子郵件格式不正確")]
    [StringLength(100, ErrorMessage = "電子郵件不可超過 100 字元")]
    public string? Email { get; set; }

    [Url(ErrorMessage = "網址格式不正確")]
    [StringLength(500, ErrorMessage = "網址不可超過 500 字元")]
    public string? WebsiteUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}