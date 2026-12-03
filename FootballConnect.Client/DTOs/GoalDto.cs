namespace FootballConnect.Client.DTOs;

public class GoalDto
{
    public int GoalId { get; set; }

    public int MatchId { get; set; }

    public int PlayerId { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public int ClubId { get; set; }

    public string ClubName { get; set; } = string.Empty;

    public int Minute { get; set; }

    public int StoppageTime { get; set; }
}
