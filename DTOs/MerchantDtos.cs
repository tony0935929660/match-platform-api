using System.ComponentModel.DataAnnotations;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.DTOs;

public class ApplyMerchantDto
{
    [Required(ErrorMessage = "商家名稱為必填項目")]
    [StringLength(200, ErrorMessage = "商家名稱不得超過200個字元")]
    public string BusinessName { get; set; } = string.Empty;

    [Required(ErrorMessage = "地址為必填項目")]
    [StringLength(500, ErrorMessage = "地址不得超過500個字元")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "電話為必填項目")]
    [StringLength(20, ErrorMessage = "電話不得超過20個字元")]
    [Phone(ErrorMessage = "請輸入有效的電話號碼")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "店面圖片路徑不得超過255個字元")]
    public string? StoreImage { get; set; }
}

public class ReviewMerchantDto
{
    [Required]
    public MerchantStatus Status { get; set; }

    [StringLength(500, ErrorMessage = "審核備註不得超過500個字元")]
    public string? ReviewNote { get; set; }
}

public class MerchantDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? StoreImage { get; set; }
    public MerchantStatus Status { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    // 關聯的用戶資訊
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
}
