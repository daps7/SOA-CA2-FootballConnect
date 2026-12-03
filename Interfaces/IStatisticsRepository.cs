using FootballConnect.Models;

namespace FootballConnect.Interfaces;

public interface IStatisticsRepository
{
    Task<IEnumerable<Player>> GetPlayersWithGoalsAsync();

    Task<Player?> GetPlayerWithGoalsAsync(int playerId);

    Task<IEnumerable<Club>> GetAllClubsAsync();

    Task<Club?> GetClubByIdAsync(int clubId);

    Task<IEnumerable<Match>> GetCompletedMatchesAsync();
}
