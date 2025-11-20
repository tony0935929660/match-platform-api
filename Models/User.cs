using System.ComponentModel.DataAnnotations;

namespace MatchPlatformApi.Models;

public class User
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string LineId { get; set; } = string.Empty;

    [StringLength(100)]
    public string? LineName { get; set; }  // LINE 顯示名稱

    [StringLength(100)]
    public string? Name { get; set; }      // 用戶自定義名稱

    [StringLength(20)]
    [Phone]
    public string? Phone { get; set; }

    [StringLength(255)]
    [EmailAddress]
    public string? Email { get; set; }

    public bool IsAdmin { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
