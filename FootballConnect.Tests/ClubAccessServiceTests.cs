using System.Security.Claims;
using FootballConnect.Constants;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Microsoft.AspNetCore.Identity;
using Moq;
using Xunit;
using Match = FootballConnect.Models.Match;

namespace FootballConnect.Tests;

public class ClubAccessServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IPlayerRepository> _players = new();
    private readonly Mock<IMatchRepository> _matches = new();
    private readonly Mock<IGoalRepository> _goals = new();
    private readonly ClubAccessService _service;

    public ClubAccessServiceTests()
    {
        _userManager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);

        _service = new ClubAccessService(_userManager.Object, _players.Object, _matches.Object, _goals.Object);
    }

    [Fact]
    public async Task CanManageClubAsync_RejectsUnauthenticatedUser()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.False(await _service.CanManageClubAsync(principal, 1));
        _userManager.Verify(manager => manager.GetUserAsync(It.IsAny<ClaimsPrincipal>()), Times.Never);
    }

    [Fact]
    public async Task CanManageClubAsync_RejectsNonexistentUser()
    {
        var principal = CreatePrincipal(RoleNames.Manager);
        _userManager.Setup(manager => manager.GetUserAsync(principal)).ReturnsAsync((ApplicationUser?)null);

        Assert.False(await _service.CanManageClubAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageClubAsync_AllowsAdministrator()
    {
        var principal = SetupUser(RoleNames.Admin, null);

        Assert.True(await _service.CanManageClubAsync(principal, 99));
    }

    [Fact]
    public async Task CanManageClubAsync_RejectsPlayer()
    {
        var principal = SetupUser(RoleNames.Player, 1, claimedRole: RoleNames.Manager);

        Assert.False(await _service.CanManageClubAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageClubAsync_AllowsManagerOfOwnClub()
    {
        var principal = SetupUser(RoleNames.Manager, 1);

        Assert.True(await _service.CanManageClubAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageClubAsync_RejectsUnrelatedClub()
    {
        var principal = SetupUser(RoleNames.Manager, 1);

        Assert.False(await _service.CanManageClubAsync(principal, 2));
    }

    [Fact]
    public async Task CanManageClubAsync_RejectsManagerWithoutClub()
    {
        var principal = SetupUser(RoleNames.Manager, null);

        Assert.False(await _service.CanManageClubAsync(principal, 1));
    }

    [Fact]
    public async Task CanManagePlayerAsync_AllowsOwnClubPlayer()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        _players.Setup(repo => repo.GetByIdAsync(1)).ReturnsAsync(new Player { PlayerId = 1, ClubId = 1 });

        Assert.True(await _service.CanManagePlayerAsync(principal, 1));
    }

    [Fact]
    public async Task CanManagePlayerAsync_RejectsUnrelatedPlayer()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        _players.Setup(repo => repo.GetByIdAsync(2)).ReturnsAsync(new Player { PlayerId = 2, ClubId = 2 });

        Assert.False(await _service.CanManagePlayerAsync(principal, 2));
    }

    [Fact]
    public async Task CanManagePlayerAsync_RejectsNonexistentPlayer()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        _players.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Player?)null);

        Assert.False(await _service.CanManagePlayerAsync(principal, 999));
    }

    [Fact]
    public async Task CanManageMatchAsync_AllowsHomeClubManager()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        SetupMatch(1, homeClubId: 1, awayClubId: 2);

        Assert.True(await _service.CanManageMatchAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageMatchAsync_AllowsAwayClubManager()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        SetupMatch(1, homeClubId: 2, awayClubId: 1);

        Assert.True(await _service.CanManageMatchAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageMatchAsync_RejectsUnrelatedMatch()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        SetupMatch(1, homeClubId: 2, awayClubId: 3);

        Assert.False(await _service.CanManageMatchAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageMatchAsync_RejectsNonexistentMatch()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        _matches.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Match?)null);

        Assert.False(await _service.CanManageMatchAsync(principal, 999));
    }

    [Fact]
    public async Task CanManageGoalAsync_AllowsOwnClubGoal()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        SetupMatch(7, homeClubId: 1, awayClubId: 2);
        SetupGoal(1, matchId: 7, clubId: 1);

        Assert.True(await _service.CanManageGoalAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageGoalAsync_AllowsOppositionGoal()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        SetupMatch(7, homeClubId: 1, awayClubId: 2);
        SetupGoal(1, matchId: 7, clubId: 2);

        Assert.True(await _service.CanManageGoalAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageGoalAsync_RejectsUnrelatedGoal()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        SetupMatch(7, homeClubId: 2, awayClubId: 3);
        SetupGoal(1, matchId: 7, clubId: 2);

        Assert.False(await _service.CanManageGoalAsync(principal, 1));
    }

    [Fact]
    public async Task CanManageGoalAsync_RejectsNonexistentGoal()
    {
        var principal = SetupUser(RoleNames.Manager, 1);
        _goals.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Goal?)null);

        Assert.False(await _service.CanManageGoalAsync(principal, 999));
    }

    private static ClaimsPrincipal CreatePrincipal(string role)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "test-user-1"),
                new Claim(ClaimTypes.Role, role)
            ],
            "TestAuthentication");

        return new ClaimsPrincipal(identity);
    }

    private ClaimsPrincipal SetupUser(string role, int? clubId, string? claimedRole = null)
    {
        var principal = CreatePrincipal(claimedRole ?? role);
        var user = new ApplicationUser { Id = "test-user-1", ClubId = clubId };

        _userManager.Setup(manager => manager.GetUserAsync(principal)).ReturnsAsync(user);
        _userManager.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(new[] { role });

        return principal;
    }

    private void SetupMatch(int matchId, int homeClubId, int awayClubId)
    {
        var match = new Match { MatchId = matchId, HomeClubId = homeClubId, AwayClubId = awayClubId };
        _matches.Setup(repo => repo.GetByIdAsync(matchId)).ReturnsAsync(match);
    }

    private void SetupGoal(int goalId, int matchId, int clubId)
    {
        var goal = new Goal { GoalId = goalId, MatchId = matchId, ClubId = clubId };
        _goals.Setup(repo => repo.GetByIdAsync(goalId)).ReturnsAsync(goal);
    }
}
