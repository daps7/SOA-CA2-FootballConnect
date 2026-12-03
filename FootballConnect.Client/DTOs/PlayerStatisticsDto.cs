namespace FootballConnect.Client.DTOs;

public class PlayerStatisticsDto
{
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public int ClubId { get; set; }
    public string ClubName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int TotalGoals { get; set; }
    public int MatchesScoredIn { get; set; }
    public int FirstHalfGoals { get; set; }
    public int SecondHalfGoals { get; set; }
    public int StoppageTimeGoals { get; set; }
    public List<PlayerClubStatisticsDto> GoalsByClub { get; set; } = new();
}
