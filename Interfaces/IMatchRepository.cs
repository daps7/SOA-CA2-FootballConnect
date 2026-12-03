using FootballConnect.Models;

namespace FootballConnect.Interfaces;

public interface IMatchRepository
{
    Task<IEnumerable<Match>> GetAllAsync();

    Task<Match?> GetByIdAsync(int id);

    Task<IEnumerable<Match>> GetByClubIdAsync(int clubId);

    Task<Match> AddAsync(Match match);

    Task UpdateAsync(Match match);

    Task DeleteAsync(Match match);
}
