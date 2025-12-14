using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class Merchant
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "使用者 ID 為必填")]
    public int UserId { get; set; }

    [Required(ErrorMessage = "商家名稱為必填")]
    [StringLength(200, ErrorMessage = "商家名稱長度不可超過 200 字元")]
    public string BusinessName { get; set; } = string.Empty;

    [Required(ErrorMessage = "地址為必填")]
    [StringLength(500, ErrorMessage = "地址長度不可超過 500 字元")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "電話為必填")]
    [StringLength(20, ErrorMessage = "電話長度不可超過 20 字元")]
    [Phone(ErrorMessage = "電話格式不正確")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "商家圖片路徑長度不可超過 255 字元")]
    public string? StoreImage { get; set; }

    [Required(ErrorMessage = "商家狀態為必填")]
    public MerchantStatus Status { get; set; } = MerchantStatus.Pending;

    [StringLength(500, ErrorMessage = "審核備註長度不可超過 500 字元")]
    public string? ReviewNote { get; set; }

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;
}