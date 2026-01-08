using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class Match
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "���ɦW�٬�����")]
    [StringLength(100, ErrorMessage = "���ɦW�٪��פ��i�W�L 100 �r��")]
    public required string Name { get; set; }

    [Required(ErrorMessage = "�ϰ쬰����")]
    public required Area Area { get; set; }

    [Required(ErrorMessage = "運動類型必填")]
    public required Sport Sport { get; set; }

    public int? GroupId { get; set; }

    [Required(ErrorMessage = "���a�W�٬�����")]
    [StringLength(100, ErrorMessage = "���a�W�٪��פ��i�W�L 100 �r��")]
    public required string Court { get; set; }

    [Required(ErrorMessage = "�a�}������")]
    [StringLength(255, ErrorMessage = "�a�}���פ��i�W�L 255 �r��")]
    public required string Address { get; set; }

    [Required(ErrorMessage = "�}�l�ɶ�������")]
    public required DateTime DateTime { get; set; }

    [Required(ErrorMessage = "�����ɶ�������")]
    public required DateTime EndDateTime { get; set; }

    [Required(ErrorMessage = "���欰����")]
    [Range(0, int.MaxValue, ErrorMessage = "���楲���j��ε��� 0")]
    public required int Price { get; set; }

    [Required(ErrorMessage = "�p�O��쬰����")]
    public required BillingUnit Unit { get; set; }

    [Range(1, 100, ErrorMessage = "�ݨD�H�ƥ������� 1 �� 100 ����")]
    public int? RequiredPeople { get; set; }

    [Range(1.0, float.MaxValue, ErrorMessage = "�̰����ť����j��ε��� 1.0")]
    public float? MaxGrade { get; set; }

    [Range(1.0, float.MaxValue, ErrorMessage = "�̧C���ť����j��ε��� 1.0")]
    public float? MinGrade { get; set; }

    [StringLength(500, ErrorMessage = "�Ƶ����פ��i�W�L 500 �r��")]
    public string? Remark { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "�X�ȥ[�J�ɭ������j��ε��� 0 ����")]
    public int? GuestPlayerJoinBeforeStartMinutes { get; set; }

    public bool? IsGuestPlayerAllowed { get; set; }

    public bool? IsScoreRecordEnabled { get; set; }

    public bool IsReminderSent { get; set; } = false;

    public DateTime? ReminderSentAt { get; set; }

    [Required(ErrorMessage = "�إ߮ɶ�������")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "��s�ɶ�������")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("GroupId")]
    public virtual Group? Group { get; set; }

    public virtual ICollection<Participant> Participants { get; set; } = new List<Participant>();

    public virtual ICollection<ScoreRecord> ScoreRecords { get; set; } = new List<ScoreRecord>();
}