using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class GoalService(ApiService apiService)
{
    public async Task<List<GoalDto>> GetAllAsync() =>
        await apiService.GetAsync<List<GoalDto>>("api/goals") ?? [];

    public Task<GoalDto?> GetByIdAsync(int id) =>
        apiService.GetAsync<GoalDto>($"api/goals/{id}");

    public async Task<List<GoalDto>> GetByMatchIdAsync(int matchId) =>
        await apiService.GetAsync<List<GoalDto>>($"api/matches/{matchId}/goals") ?? [];

    public async Task<List<GoalDto>> GetByPlayerIdAsync(int playerId) =>
        await apiService.GetAsync<List<GoalDto>>($"api/players/{playerId}/goals") ?? [];

    public Task<HttpResponseMessage> CreateAsync(CreateGoalDto dto) =>
        apiService.PostAsync("api/goals", dto);

    public Task<HttpResponseMessage> UpdateAsync(int id, UpdateGoalDto dto) =>
        apiService.PutAsync($"api/goals/{id}", dto);

    public Task<HttpResponseMessage> DeleteAsync(int id) =>
        apiService.DeleteAsync($"api/goals/{id}");
}
