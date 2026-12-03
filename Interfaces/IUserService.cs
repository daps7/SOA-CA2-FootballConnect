using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserDto>> GetAllAsync();

    Task<UserDto?> GetByIdAsync(string id);

    Task<bool> UpdateRoleAsync(string id, UpdateUserRoleDto dto);
}
