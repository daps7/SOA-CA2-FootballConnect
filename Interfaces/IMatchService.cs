using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IMatchService
{
    Task<IEnumerable<MatchDto>> GetAllAsync();

    Task<MatchDto?> GetByIdAsync(int id);

    Task<IEnumerable<MatchDto>> GetByClubIdAsync(int clubId);

    Task<MatchDto> CreateAsync(CreateMatchDto dto);

    Task<bool> UpdateAsync(int id, UpdateMatchDto dto);

    Task<bool> DeleteAsync(int id);
}
