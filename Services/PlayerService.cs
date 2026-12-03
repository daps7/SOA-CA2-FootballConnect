using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;

namespace FootballConnect.Services;

public class PlayerService(IPlayerRepository players, IClubRepository clubs) : IPlayerService
{
    public async Task<IEnumerable<PlayerDto>> GetAllAsync()
    {
        return (await players.GetAllAsync()).Select(MapToDto);
    }

    public async Task<PlayerDto?> GetByIdAsync(int id)
    {
        var player = await players.GetByIdAsync(id);
        return player is null ? null : MapToDto(player);
    }

    public async Task<IEnumerable<PlayerDto>?> GetByClubIdAsync(int clubId)
    {
        if (await clubs.GetByIdAsync(clubId) is null)
        {
            return null;
        }

        return (await players.GetByClubIdAsync(clubId)).Select(MapToDto);
    }

    public async Task<PlayerDto?> CreateAsync(CreatePlayerDto dto)
    {
        var club = await clubs.GetByIdAsync(dto.ClubId);
        if (club is null)
        {
            return null;
        }

        var player = await players.AddAsync(new Player
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Position = dto.Position.Trim(),
            ClubId = club.ClubId,
            Club = club
        });

        return MapToDto(player);
    }

    public async Task<PlayerUpdateResult> UpdateAsync(int id, UpdatePlayerDto dto)
    {
        var player = await players.GetByIdAsync(id);
        if (player is null)
        {
            return PlayerUpdateResult.PlayerNotFound;
        }

        var club = await clubs.GetByIdAsync(dto.ClubId);
        if (club is null)
        {
            return PlayerUpdateResult.ClubNotFound;
        }

        player.FirstName = dto.FirstName.Trim();
        player.LastName = dto.LastName.Trim();
        player.Position = dto.Position.Trim();
        player.ClubId = club.ClubId;
        player.Club = club;

        await players.UpdateAsync(player);
        return PlayerUpdateResult.Updated;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var player = await players.GetByIdAsync(id);
        if (player is null)
        {
            return false;
        }

        await players.DeleteAsync(player);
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
            ClubName = player.Club.Name
        };
    }
}
