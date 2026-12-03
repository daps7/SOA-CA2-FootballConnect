using System.ComponentModel.DataAnnotations;

namespace FootballConnect.Client.DTOs;

public class CreateGoalDto
{
    [Range(1, int.MaxValue)]
    public int MatchId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a goalscorer.")]
    public int PlayerId { get; set; }

    [Range(1, 90, ErrorMessage = "Minute must be between 1 and 90.")]
    public int Minute { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Stoppage time cannot be negative.")]
    public int StoppageTime { get; set; }
}
