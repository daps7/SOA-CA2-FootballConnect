using FootballConnect.Models;

namespace FootballConnect.Interfaces;

public interface IClubRepository
{
    Task<IEnumerable<Club>> GetAllAsync();

    Task<Club?> GetByIdAsync(int id);

    Task<Club> AddAsync(Club club);

    Task UpdateAsync(Club club);

    Task DeleteAsync(Club club);
}
