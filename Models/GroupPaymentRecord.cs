using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class GroupPaymentRecord
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "球團 ID 為必填")]
    public int GroupId { get; set; }

    [Required(ErrorMessage = "使用者 ID 為必填")]
    public int UserId { get; set; }

    [Required(ErrorMessage = "繳費類型為必填")]
    public PaymentType PaymentType { get; set; }

    [Required(ErrorMessage = "金額為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "金額必須大於等於 0")]
    public int Amount { get; set; }

    [StringLength(500, ErrorMessage = "備註不可超過 500 字元")]
    public string? Remark { get; set; }
    
    public DateTime? PaymentDate { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "是否已繳費為必填")]
    public bool IsPaid { get; set; } = true;

    public int? MatchId { get; set; }

    // Navigation properties
    [ForeignKey("GroupId")]
    public Group? Group { get; set; }

    [ForeignKey("UserId")]
    public User? User { get; set; }

    [ForeignKey("MatchId")]
    public Match? Match { get; set; }
}
