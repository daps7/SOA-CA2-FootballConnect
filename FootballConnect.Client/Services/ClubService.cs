using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class ClubService(ApiService apiService)
{
    public async Task<List<ClubDto>> GetAllAsync()
    {
        return await apiService.GetAsync<List<ClubDto>>("api/clubs") ?? [];
    }

    public Task<ClubDto?> GetByIdAsync(int id) =>
        apiService.GetAsync<ClubDto>($"api/clubs/{id}");

    public Task<HttpResponseMessage> CreateAsync(CreateClubDto dto) =>
        apiService.PostAsync("api/clubs", dto);

    public Task<HttpResponseMessage> UpdateAsync(int id, UpdateClubDto dto) =>
        apiService.PutAsync($"api/clubs/{id}", dto);

    public Task<HttpResponseMessage> DeleteAsync(int id) =>
        apiService.DeleteAsync($"api/clubs/{id}");
}
