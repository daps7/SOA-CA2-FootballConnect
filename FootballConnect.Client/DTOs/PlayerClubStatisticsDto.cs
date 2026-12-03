namespace FootballConnect.Client.DTOs;

public class PlayerClubStatisticsDto
{
    public int ClubId { get; set; }
    public string ClubName { get; set; } = string.Empty;
    public int TotalGoals { get; set; }
}
