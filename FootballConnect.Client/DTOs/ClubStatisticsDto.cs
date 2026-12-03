namespace FootballConnect.Client.DTOs;

public class ClubStatisticsDto
{
    public int ClubId { get; set; }
    public string ClubName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Draws { get; set; }
    public int Losses { get; set; }
    public int GoalsFor { get; set; }
    public int GoalsAgainst { get; set; }
    public int GoalDifference { get; set; }
    public int Points { get; set; }
    public double WinPercentage { get; set; }
    public int CleanSheets { get; set; }
    public int HomeWins { get; set; }
    public int AwayWins { get; set; }
}
