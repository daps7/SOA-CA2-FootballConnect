using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IGoalService
{
    Task<IEnumerable<GoalDto>> GetAllAsync();

    Task<GoalDto?> GetByIdAsync(int id);

    Task<IEnumerable<GoalDto>> GetByMatchIdAsync(int matchId);

    Task<IEnumerable<GoalDto>> GetByPlayerIdAsync(int playerId);

    Task<GoalDto> CreateAsync(CreateGoalDto dto);

    Task<bool> UpdateAsync(int id, UpdateGoalDto dto);

    Task<bool> DeleteAsync(int id);
}
