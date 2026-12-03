using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class UserService(ApiService apiService)
{
    public async Task<List<UserDto>> GetAllAsync() =>
        await apiService.GetAsync<List<UserDto>>("api/users") ?? [];

    public Task<UserDto?> GetByIdAsync(string userId) =>
        apiService.GetAsync<UserDto>($"api/users/{Uri.EscapeDataString(userId)}");

    public Task<HttpResponseMessage> UpdateRoleAsync(string userId, UpdateUserRoleDto dto) =>
        apiService.PutAsync($"api/users/{Uri.EscapeDataString(userId)}/role", dto);
}
