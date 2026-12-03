using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IStatisticsService
{
    Task<IEnumerable<PlayerStatisticsDto>> GetAllPlayerStatisticsAsync();

    Task<PlayerStatisticsDto?> GetPlayerStatisticsAsync(int playerId);

    Task<IEnumerable<PlayerStatisticsDto>> GetTopScorersAsync(int limit);

    Task<IEnumerable<ClubStatisticsDto>> GetAllClubStatisticsAsync();

    Task<ClubStatisticsDto?> GetClubStatisticsAsync(int clubId);

    Task<IEnumerable<LeagueTableEntryDto>> GetLeagueTableAsync();
}
