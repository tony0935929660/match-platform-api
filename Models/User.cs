using System.ComponentModel.DataAnnotations;

namespace MatchPlatformApi.Models;

public class User
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "LINE ID 為必填")]
    [StringLength(50, ErrorMessage = "LINE ID 長度不可超過 50 字元")]
    public string LineId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Public ID 為必填")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Public ID 必須為 8 碼")]
    public string PublicId { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "LINE 顯示名稱長度不可超過 100 字元")]
    public string? LineName { get; set; }

    [StringLength(100, ErrorMessage = "使用者名稱長度不可超過 100 字元")]
    public string? Name { get; set; }

    [StringLength(20, ErrorMessage = "電話長度不可超過 20 字元")]
    [Phone(ErrorMessage = "電話格式不正確")]
    public string? Phone { get; set; }

    [StringLength(255, ErrorMessage = "Email 長度不可超過 255 字元")]
    [EmailAddress(ErrorMessage = "Email 格式不正確")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "管理員權限設定為必填")]
    public bool IsAdmin { get; set; } = false;

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}