using FootballConnect.Models;

namespace FootballConnect.Interfaces;

public interface IStatisticsRepository
{
    Task<IEnumerable<Player>> GetPlayersWithGoalsAsync();

    Task<Player?> GetPlayerWithGoalsAsync(int playerId);
}
