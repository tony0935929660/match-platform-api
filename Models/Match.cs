using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Models;

public class Match
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Court { get; set; } = string.Empty;

    [Required]
    public Area Area { get; set; }

    [Required]
    [StringLength(255)]
    public string Address { get; set; } = string.Empty;

    [Required]
    public DateTime DateTime { get; set; }

    [Required]
    public DateTime EndDateTime { get; set; }

    [Required]
    public int Price { get; set; }

    [Required]
    public TimeUnit Unit { get; set; } = TimeUnit.Once;

    [Required]
    [Range(1, 100)]
    public int RequiredPeople { get; set; }

    [Range(1.0, float.MaxValue)]
    public float? MaxGrade { get; set; }

    [Range(1.0, float.MaxValue)]
    public float? MinGrade { get; set; }

    [StringLength(500)]
    public string? Remark { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<Participant> Participants { get; set; } = new List<Participant>();
}
