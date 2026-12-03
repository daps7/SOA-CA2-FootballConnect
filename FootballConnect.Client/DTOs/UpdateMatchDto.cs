using System.ComponentModel.DataAnnotations;

namespace FootballConnect.Client.DTOs;

public class UpdateMatchDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a home club.")]
    public int HomeClubId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select an away club.")]
    public int AwayClubId { get; set; }

    [Required(ErrorMessage = "Please select a match date.")]
    public DateTime? MatchDate { get; set; }

    [Required, StringLength(150)]
    public string Venue { get; set; } = string.Empty;

    [EnumDataType(typeof(MatchStatus))]
    public MatchStatus Status { get; set; }
}
