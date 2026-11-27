using FootballConnect.DTOs;

namespace FootballConnect.Interfaces;

public interface IClubService
{
    Task<IEnumerable<ClubDto>> GetAllAsync();

    Task<ClubDto?> GetByIdAsync(int id);

    Task<ClubDto> CreateAsync(CreateClubDto clubDto);

    Task<bool> UpdateAsync(int id, UpdateClubDto clubDto);

    Task<bool> DeleteAsync(int id);
}
