using System.ComponentModel.DataAnnotations;

namespace FootballConnect.DTOs;

public class CreateMatchDto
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
}
