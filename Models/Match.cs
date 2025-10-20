using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MatchPlatformApi.Emums;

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
    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal PricePerPeople { get; set; }

    [StringLength(500)]
    public string? Remark { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
