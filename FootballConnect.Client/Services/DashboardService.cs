using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class DashboardService(ApiService apiService)
{
    public async Task<DashboardDto> GetDashboardAsync()
    {
        var clubsTask = apiService.GetAsync<List<ClubDto>>("api/clubs");
        var playersTask = apiService.GetAsync<List<PlayerDto>>("api/players");
        var matchesTask = apiService.GetAsync<List<MatchDto>>("api/matches");
        var goalsTask = apiService.GetAsync<List<GoalDto>>("api/goals");
        var tableTask = apiService.GetAsync<List<LeagueTableEntryDto>>("api/statistics/league-table");
        var scorersTask = apiService.GetAsync<List<PlayerStatisticsDto>>("api/statistics/top-scorers?limit=5");

        await Task.WhenAll(clubsTask, playersTask, matchesTask, goalsTask, tableTask, scorersTask);

        var matches = await matchesTask ?? [];
        return new DashboardDto
        {
            TotalClubs = (await clubsTask)?.Count ?? 0,
            TotalPlayers = (await playersTask)?.Count ?? 0,
            TotalMatches = matches.Count,
            TotalGoals = (await goalsTask)?.Count ?? 0,
            CompletedMatches = matches.Count(match => match.Status == MatchStatus.Completed),
            UpcomingMatches = matches.Count(match => match.Status == MatchStatus.Scheduled),
            LiveMatches = matches.Count(match => match.Status == MatchStatus.InProgress),
            LeagueTable = (await tableTask ?? []).Take(5).ToList(),
            TopScorers = (await scorersTask ?? []).Take(5).ToList(),
            LatestResult = matches
                .Where(match => match.Status == MatchStatus.Completed)
                .OrderByDescending(match => match.MatchDate)
                .ThenByDescending(match => match.MatchId)
                .FirstOrDefault()
        };
    }
}
