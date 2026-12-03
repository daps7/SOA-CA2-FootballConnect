using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;

namespace FootballConnect.Services;

public class PlayerService : IPlayerService
{
    private readonly IPlayerRepository _playerRepository;
    private readonly IClubRepository _clubRepository;

    public PlayerService(IPlayerRepository playerRepository, IClubRepository clubRepository)
    {
        _playerRepository = playerRepository;
        _clubRepository = clubRepository;
    }

    public async Task<IEnumerable<PlayerDto>> GetAllAsync()
    {
        return (await _playerRepository.GetAllAsync()).Select(MapToDto);
    }

    public async Task<PlayerDto?> GetByIdAsync(int id)
    {
        var player = await _playerRepository.GetByIdAsync(id);
        return player is null ? null : MapToDto(player);
    }

    public async Task<IEnumerable<PlayerDto>> GetByClubIdAsync(int clubId)
    {
        if (await _clubRepository.GetByIdAsync(clubId) is null)
        {
            throw new KeyNotFoundException("Club does not exist.");
        }

        return (await _playerRepository.GetByClubIdAsync(clubId)).Select(MapToDto);
    }

    public async Task<PlayerDto> CreateAsync(CreatePlayerDto dto)
    {
        var club = await _clubRepository.GetByIdAsync(dto.ClubId);
        if (club is null)
        {
            throw new KeyNotFoundException("Club does not exist.");
        }

        var player = await _playerRepository.AddAsync(new Player
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Position = dto.Position.Trim(),
            ClubId = club.ClubId,
            Club = club
        });

        return MapToDto(player);
    }

    public async Task<bool> UpdateAsync(int id, UpdatePlayerDto dto)
    {
        var player = await _playerRepository.GetByIdAsync(id);
        if (player is null)
        {
            return false;
        }

        var club = await _clubRepository.GetByIdAsync(dto.ClubId);
        if (club is null)
        {
            throw new KeyNotFoundException("Club does not exist.");
        }

        player.FirstName = dto.FirstName.Trim();
        player.LastName = dto.LastName.Trim();
        player.Position = dto.Position.Trim();
        player.ClubId = club.ClubId;
        player.Club = club;

        await _playerRepository.UpdateAsync(player);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var player = await _playerRepository.GetByIdAsync(id);
        if (player is null)
        {
            return false;
        }

        await _playerRepository.DeleteAsync(player);
        return true;
    }

    private static PlayerDto MapToDto(Player player)
    {
        return new PlayerDto
        {
            PlayerId = player.PlayerId,
            FirstName = player.FirstName,
            LastName = player.LastName,
            Position = player.Position,
            ClubId = player.ClubId,
            ClubName = player.Club?.Name ?? string.Empty
        };
    }
}
