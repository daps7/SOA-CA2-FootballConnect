using System.Security.Claims;

namespace FootballConnect.Interfaces;

public interface IClubAccessService
{
    Task<bool> CanManageClubAsync(ClaimsPrincipal principal, int clubId);

    Task<bool> CanManagePlayerAsync(ClaimsPrincipal principal, int playerId);

    Task<bool> CanManageMatchAsync(ClaimsPrincipal principal, int matchId);

    Task<bool> CanManageGoalAsync(ClaimsPrincipal principal, int goalId);
}
