namespace FootballConnect.Models;

public class Match
{
    public int MatchId { get; set; }

    public int HomeClubId { get; set; }

    public Club HomeClub { get; set; } = null!;

    public int AwayClubId { get; set; }

    public Club AwayClub { get; set; } = null!;

    public DateTime MatchDate { get; set; }

    public string Venue { get; set; } = string.Empty;

    public MatchStatus Status { get; set; }
        = MatchStatus.Scheduled;

    public ICollection<Goal> Goals { get; set; }
        = new List<Goal>();
}
