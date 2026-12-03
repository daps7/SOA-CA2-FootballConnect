using FootballConnect.Constants;
using FootballConnect.Data;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Services;

public class UserService(
    UserManager<ApplicationUser> userManager,
    IClubRepository clubRepository,
    IPlayerRepository playerRepository,
    ApplicationDbContext context) : IUserService
{
    public async Task<IEnumerable<UserDto>> GetAllAsync()
    {
        var users = await userManager.Users.ToListAsync();
        var result = new List<UserDto>(users.Count);

        foreach (var user in users)
        {
            result.Add(await MapToDtoAsync(user));
        }

        return result;
    }

    public async Task<UserDto?> GetByIdAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        return user is null ? null : await MapToDtoAsync(user);
    }

    public async Task<bool> UpdateRoleAsync(string id, UpdateUserRoleDto dto)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return false;
        }

        if (dto.Role is not (RoleNames.Admin or RoleNames.Manager or RoleNames.Player))
        {
            throw new ArgumentException("Invalid role.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Contains(RoleNames.Admin))
        {
            throw new InvalidOperationException("Administrator accounts cannot be modified here.");
        }

        await ValidateAssignmentAsync(id, dto);

        EnsureSucceeded(await userManager.RemoveFromRolesAsync(user, currentRoles));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, dto.Role));

        user.ClubId = dto.Role == RoleNames.Manager ? dto.ClubId : null;
        user.PlayerId = dto.Role == RoleNames.Player ? dto.PlayerId : null;

        // Identity persists the updated links together with the new stamp.
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));
        await transaction.CommitAsync();
        return true;
    }

    private async Task ValidateAssignmentAsync(string id, UpdateUserRoleDto dto)
    {
        switch (dto.Role)
        {
            case RoleNames.Manager:
                if (dto.ClubId is not int clubId)
                {
                    throw new ArgumentException("A manager must be assigned to a club.");
                }

                if (dto.PlayerId.HasValue)
                {
                    throw new ArgumentException("Manager accounts cannot be linked to a player.");
                }

                if (await clubRepository.GetByIdAsync(clubId) is null)
                {
                    throw new KeyNotFoundException("Club does not exist.");
                }

                break;

            case RoleNames.Player:
                if (dto.ClubId.HasValue)
                {
                    throw new ArgumentException("A player's club is determined by their player record.");
                }

                if (dto.PlayerId is int playerId)
                {
                    if (await playerRepository.GetByIdAsync(playerId) is null)
                    {
                        throw new KeyNotFoundException("Player does not exist.");
                    }

                    if (await userManager.Users.AnyAsync(user => user.PlayerId == playerId && user.Id != id))
                    {
                        throw new InvalidOperationException("This player already has a linked account.");
                    }
                }

                break;

            case RoleNames.Admin:
                if (dto.ClubId.HasValue || dto.PlayerId.HasValue)
                {
                    throw new ArgumentException("Administrators cannot be assigned to a club or player.");
                }

                break;
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
        }
    }

    private async Task<UserDto> MapToDtoAsync(ApplicationUser user)
    {
        return new UserDto
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            Roles = await userManager.GetRolesAsync(user),
            ClubId = user.ClubId,
            PlayerId = user.PlayerId
        };
    }
}
