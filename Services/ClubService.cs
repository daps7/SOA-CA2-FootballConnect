using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;

namespace FootballConnect.Services;

public class ClubService : IClubService
{
    private readonly IClubRepository _clubRepository;

    public ClubService(IClubRepository clubRepository)
    {
        _clubRepository = clubRepository;
    }

    public async Task<IEnumerable<ClubDto>> GetAllAsync()
    {
        var clubs = await _clubRepository.GetAllAsync();

        return clubs.Select(MapToDto);
    }

    public async Task<ClubDto?> GetByIdAsync(int id)
    {
        var club = await _clubRepository.GetByIdAsync(id);

        if (club == null)
        {
            return null;
        }

        return MapToDto(club);
    }

    public async Task<ClubDto> CreateAsync(CreateClubDto clubDto)
    {
        var club = new Club
        {
            Name = clubDto.Name.Trim(),
            Location = clubDto.Location.Trim()
        };

        var createdClub = await _clubRepository.AddAsync(club);

        return MapToDto(createdClub);
    }

    public async Task<bool> UpdateAsync(int id, UpdateClubDto clubDto)
    {
        var club = await _clubRepository.GetByIdAsync(id);

        if (club == null)
        {
            return false;
        }

        club.Name = clubDto.Name.Trim();
        club.Location = clubDto.Location.Trim();

        await _clubRepository.UpdateAsync(club);

        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var club = await _clubRepository.GetByIdAsync(id);

        if (club == null)
        {
            return false;
        }

        await _clubRepository.DeleteAsync(club);

        return true;
    }

    private static ClubDto MapToDto(Club club)
    {
        return new ClubDto
        {
            ClubId = club.ClubId,
            Name = club.Name,
            Location = club.Location
        };
    }
}
