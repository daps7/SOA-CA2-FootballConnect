using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IStatisticsService
{
    Task<IEnumerable<PlayerStatisticsDto>> GetAllPlayerStatisticsAsync();

    Task<PlayerStatisticsDto?> GetPlayerStatisticsAsync(int playerId);

    Task<IEnumerable<PlayerStatisticsDto>> GetTopScorersAsync(int limit);
}
