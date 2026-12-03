using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IPlayerService
{
    Task<IEnumerable<PlayerDto>> GetAllAsync();
    Task<PlayerDto?> GetByIdAsync(int id);
    Task<IEnumerable<PlayerDto>?> GetByClubIdAsync(int clubId);
    Task<PlayerDto?> CreateAsync(CreatePlayerDto dto);
    Task<PlayerUpdateResult> UpdateAsync(int id, UpdatePlayerDto dto);
    Task<bool> DeleteAsync(int id);
}

public enum PlayerUpdateResult
{
    Updated,
    PlayerNotFound,
    ClubNotFound
}
