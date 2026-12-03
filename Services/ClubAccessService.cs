using System.Security.Claims;
using FootballConnect.Constants;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.AspNetCore.Identity;

namespace FootballConnect.Services;

public class ClubAccessService(
    UserManager<ApplicationUser> userManager,
    IPlayerRepository players,
    IMatchRepository matches,
    IGoalRepository goals) : IClubAccessService
{
    public Task<bool> CanManageClubAsync(ClaimsPrincipal principal, int clubId)
    {
        return CanManageClubsAsync(principal, clubId);
    }

    public async Task<bool> CanManagePlayerAsync(ClaimsPrincipal principal, int playerId)
    {
        var player = await players.GetByIdAsync(playerId);
        return player is not null && await CanManageClubAsync(principal, player.ClubId);
    }

    public async Task<bool> CanManageMatchAsync(ClaimsPrincipal principal, int matchId)
    {
        var match = await matches.GetByIdAsync(matchId);
        return match is not null &&
            await CanManageClubsAsync(principal, match.HomeClubId, match.AwayClubId);
    }

    public async Task<bool> CanManageGoalAsync(ClaimsPrincipal principal, int goalId)
    {
        var goal = await goals.GetByIdAsync(goalId);
        return goal is not null && await CanManageMatchAsync(principal, goal.MatchId);
    }

    private async Task<bool> CanManageClubsAsync(ClaimsPrincipal principal, int clubId, int? otherClubId = null)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return false;
        }

        var roles = await userManager.GetRolesAsync(user);
        return roles.Contains(RoleNames.Admin) ||
            (roles.Contains(RoleNames.Manager) && user.ClubId is int assignedClubId &&
             (assignedClubId == clubId || assignedClubId == otherClubId));
    }
}
