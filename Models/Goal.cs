namespace FootballConnect.Models;

public class Goal
{
    public int GoalId { get; set; }

    public int MatchId { get; set; }

    public Match Match { get; set; } = null!;

    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int ClubId { get; set; }

    public Club Club { get; set; } = null!;

    public int Minute { get; set; }

    public int StoppageTime { get; set; }
}
