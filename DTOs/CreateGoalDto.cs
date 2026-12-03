using System.ComponentModel.DataAnnotations;

namespace FootballConnect.DTOs;

public class CreateGoalDto
{
    [Range(1, int.MaxValue)]
    public int MatchId { get; set; }

    [Range(1, int.MaxValue)]
    public int PlayerId { get; set; }

    [Range(1, 90)]
    public int Minute { get; set; }

    [Range(0, int.MaxValue)]
    public int StoppageTime { get; set; }
}
