using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class Match
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "比賽名稱為必填")]
    [StringLength(100, ErrorMessage = "比賽名稱長度不可超過 100 字元")]
    public required string Name { get; set; }

    [Required(ErrorMessage = "區域為必填")]
    public required Area Area { get; set; }

    [Required(ErrorMessage = "場地名稱為必填")]
    [StringLength(100, ErrorMessage = "場地名稱長度不可超過 100 字元")]
    public required string Court { get; set; }

    [Required(ErrorMessage = "地址為必填")]
    [StringLength(255, ErrorMessage = "地址長度不可超過 255 字元")]
    public required string Address { get; set; }

    [Required(ErrorMessage = "開始時間為必填")]
    public required DateTime DateTime { get; set; }

    [Required(ErrorMessage = "結束時間為必填")]
    public required DateTime EndDateTime { get; set; }

    [Required(ErrorMessage = "價格為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "價格必須大於或等於 0")]
    public required int Price { get; set; }

    [Required(ErrorMessage = "計費單位為必填")]
    public required BillingUnit Unit { get; set; }

    [Range(1, 100, ErrorMessage = "需求人數必須介於 1 到 100 之間")]
    public int? RequiredPeople { get; set; }

    [Range(1.0, float.MaxValue, ErrorMessage = "最高等級必須大於或等於 1.0")]
    public float? MaxGrade { get; set; }

    [Range(1.0, float.MaxValue, ErrorMessage = "最低等級必須大於或等於 1.0")]
    public float? MinGrade { get; set; }

    [StringLength(500, ErrorMessage = "備註長度不可超過 500 字元")]
    public string? Remark { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "訪客加入時限必須大於或等於 0 分鐘")]
    public int? GuestPlayerJoinBeforeStartMinutes { get; set; }

    public bool? IsScoreRecordEnabled { get; set; }

    [Required(ErrorMessage = "建立時間為必填")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "更新時間為必填")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<Participant> Participants { get; set; } = new List<Participant>();

    public virtual ICollection<ScoreRecord> ScoreRecords { get; set; } = new List<ScoreRecord>();
}