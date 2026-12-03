using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class MatchService(ApiService apiService)
{
    public async Task<List<MatchDto>> GetAllAsync() =>
        await apiService.GetAsync<List<MatchDto>>("api/matches") ?? [];

    public Task<MatchDto?> GetByIdAsync(int id) =>
        apiService.GetAsync<MatchDto>($"api/matches/{id}");

    public async Task<List<MatchDto>> GetByClubIdAsync(int clubId) =>
        await apiService.GetAsync<List<MatchDto>>($"api/clubs/{clubId}/matches") ?? [];

    public Task<HttpResponseMessage> CreateAsync(CreateMatchDto dto) =>
        apiService.PostAsync("api/matches", dto);

    public Task<HttpResponseMessage> UpdateAsync(int id, UpdateMatchDto dto) =>
        apiService.PutAsync($"api/matches/{id}", dto);

    public Task<HttpResponseMessage> DeleteAsync(int id) =>
        apiService.DeleteAsync($"api/matches/{id}");
}
