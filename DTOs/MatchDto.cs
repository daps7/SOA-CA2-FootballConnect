using FootballConnect.Models;

namespace FootballConnect.DTOs;

public class MatchDto
{
    public int MatchId { get; set; }

    public int HomeClubId { get; set; }

    public string HomeClubName { get; set; } = string.Empty;

    public int AwayClubId { get; set; }

    public string AwayClubName { get; set; } = string.Empty;

    public DateTime MatchDate { get; set; }

    public string Venue { get; set; } = string.Empty;

    public MatchStatus Status { get; set; }

    public int HomeScore { get; set; }

    public int AwayScore { get; set; }
}
