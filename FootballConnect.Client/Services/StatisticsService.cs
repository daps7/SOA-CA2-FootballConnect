using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class StatisticsService(ApiService apiService)
{
    public async Task<List<LeagueTableEntryDto>> GetLeagueTableAsync() =>
        await apiService.GetAsync<List<LeagueTableEntryDto>>("api/statistics/league-table") ?? [];

    public async Task<List<ClubStatisticsDto>> GetAllClubStatisticsAsync() =>
        await apiService.GetAsync<List<ClubStatisticsDto>>("api/statistics/clubs") ?? [];

    public Task<ClubStatisticsDto?> GetClubStatisticsAsync(int clubId) =>
        apiService.GetAsync<ClubStatisticsDto>($"api/statistics/clubs/{clubId}");

    public async Task<List<PlayerStatisticsDto>> GetAllPlayerStatisticsAsync() =>
        await apiService.GetAsync<List<PlayerStatisticsDto>>("api/statistics/players") ?? [];

    public Task<PlayerStatisticsDto?> GetPlayerStatisticsAsync(int playerId) =>
        apiService.GetAsync<PlayerStatisticsDto>($"api/statistics/players/{playerId}");

    public async Task<List<PlayerStatisticsDto>> GetTopScorersAsync(int limit = 10) =>
        await apiService.GetAsync<List<PlayerStatisticsDto>>($"api/statistics/top-scorers?limit={limit}") ?? [];
}
