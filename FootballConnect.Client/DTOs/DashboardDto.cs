namespace FootballConnect.Client.DTOs;

public class DashboardDto
{
    public int TotalClubs { get; set; }
    public int TotalPlayers { get; set; }
    public int TotalMatches { get; set; }
    public int TotalGoals { get; set; }
    public int CompletedMatches { get; set; }
    public int UpcomingMatches { get; set; }
    public int LiveMatches { get; set; }
    public List<LeagueTableEntryDto> LeagueTable { get; set; } = [];
    public List<PlayerStatisticsDto> TopScorers { get; set; } = [];
    public MatchDto? LatestResult { get; set; }
}
