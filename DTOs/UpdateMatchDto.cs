using System.ComponentModel.DataAnnotations;
using FootballConnect.Models;

namespace FootballConnect.DTOs;

public class UpdateMatchDto
{
    [Range(1, int.MaxValue)]
    public int HomeClubId { get; set; }

    [Range(1, int.MaxValue)]
    public int AwayClubId { get; set; }

    [Required]
    public DateTime? MatchDate { get; set; }

    [Required]
    [StringLength(150)]
    public string Venue { get; set; } = string.Empty;

    [EnumDataType(typeof(MatchStatus))]
    public MatchStatus Status { get; set; }
}
