using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class PlayerService(ApiService apiService)
{
    public async Task<List<PlayerDto>> GetAllAsync() =>
        await apiService.GetAsync<List<PlayerDto>>("api/players") ?? [];

    public Task<PlayerDto?> GetByIdAsync(int id) =>
        apiService.GetAsync<PlayerDto>($"api/players/{id}");

    public async Task<List<PlayerDto>> GetByClubIdAsync(int clubId) =>
        await apiService.GetAsync<List<PlayerDto>>($"api/clubs/{clubId}/players") ?? [];

    public Task<HttpResponseMessage> CreateAsync(CreatePlayerDto dto) =>
        apiService.PostAsync("api/players", dto);

    public Task<HttpResponseMessage> UpdateAsync(int id, UpdatePlayerDto dto) =>
        apiService.PutAsync($"api/players/{id}", dto);

    public Task<HttpResponseMessage> DeleteAsync(int id) =>
        apiService.DeleteAsync($"api/players/{id}");
}
