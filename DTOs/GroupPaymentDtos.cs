using System.ComponentModel.DataAnnotations;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.DTOs;

public record CreateGroupPaymentRequest
{
    [Required(ErrorMessage = "使用者 ID 為必填")]
    public int UserId { get; init; }

    [Required(ErrorMessage = "繳費類型為必填")]
    public PaymentType PaymentType { get; init; }

    [Required(ErrorMessage = "金額為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "金額必須大於等於 0")]
    public int Amount { get; init; }

    [StringLength(500, ErrorMessage = "備註不可超過 500 字元")]
    public string? Remark { get; init; }

    [Required(ErrorMessage = "繳費日期為必填")]
    public DateTime PaymentDate { get; init; }

    public DateTime? StartDate { get; init; }

    public DateTime? EndDate { get; init; }
}

public record UpdateGroupPaymentRequest
{
    [Required(ErrorMessage = "繳費類型為必填")]
    public PaymentType PaymentType { get; init; }

    [Required(ErrorMessage = "金額為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "金額必須大於等於 0")]
    public int Amount { get; init; }

    [StringLength(500, ErrorMessage = "備註不可超過 500 字元")]
    public string? Remark { get; init; }

    [Required(ErrorMessage = "繳費日期為必填")]
    public DateTime PaymentDate { get; init; }

    public DateTime? StartDate { get; init; }

    public DateTime? EndDate { get; init; }
}

public record GroupPaymentResponse
{
    public int Id { get; init; }
    public int GroupId { get; init; }
    public string GroupName { get; init; } = string.Empty;
    public int UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string? UserLineName { get; init; }
    public PaymentType PaymentType { get; init; }
    public string PaymentTypeDisplay { get; init; } = string.Empty;
    public int Amount { get; init; }
    public string? Remark { get; init; }
    public DateTime? PaymentDate { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public record GroupPaymentListResponse
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public PaymentType PaymentType { get; init; }
    public string PaymentTypeDisplay { get; init; } = string.Empty;
    public int Amount { get; init; }
    public DateTime? PaymentDate { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public bool IsPaid { get; init; }
}
