using FootballConnect.Controllers;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace FootballConnect.Tests;

public class ApiControllerTests
{
    private readonly IClubAccessService _clubAccess = Mock.Of<IClubAccessService>();

    [Fact]
    public async Task ClubGetById_ReturnsClub()
    {
        var club = new ClubDto { ClubId = 7, Name = "Dundalk FC" };
        var service = new Mock<IClubService>();
        service.Setup(s => s.GetByIdAsync(7)).ReturnsAsync(club);
        var controller = new ClubController(service.Object, _clubAccess);

        var result = await controller.GetById(7);

        Assert.Same(club, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task ClubGetById_ReturnsNotFound()
    {
        var service = new Mock<IClubService>();
        service.Setup(s => s.GetByIdAsync(42)).ReturnsAsync((ClubDto?)null);
        var controller = new ClubController(service.Object, _clubAccess);

        var result = await controller.GetById(42);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task ClubCreate_ReturnsCreated()
    {
        var request = new CreateClubDto { Name = "Dundalk FC", Location = "Dundalk" };
        var club = new ClubDto { ClubId = 7, Name = request.Name };
        var service = new Mock<IClubService>();
        service.Setup(s => s.CreateAsync(request)).ReturnsAsync(club);
        var controller = new ClubController(service.Object, _clubAccess);

        var result = await controller.Create(request);

        Assert.Same(club, Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    }

    [Fact]
    public async Task PlayerGetById_ReturnsPlayer()
    {
        var player = new PlayerDto { PlayerId = 9, FirstName = "Cian" };
        var service = new Mock<IPlayerService>();
        service.Setup(s => s.GetByIdAsync(9)).ReturnsAsync(player);
        var controller = new PlayerController(service.Object, _clubAccess);

        var result = await controller.GetById(9);

        Assert.Same(player, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task PlayerGetByClub_ReturnsPlayers()
    {
        PlayerDto[] players = [new PlayerDto { PlayerId = 9, ClubId = 7 }];
        var service = new Mock<IPlayerService>();
        service.Setup(s => s.GetByClubIdAsync(7)).ReturnsAsync(players);
        var controller = new PlayerController(service.Object, _clubAccess);

        var result = await controller.GetByClub(7);

        Assert.Same(players, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task PlayerGetByClub_ReturnsNotFoundForUnknownClub()
    {
        var service = new Mock<IPlayerService>();
        service.Setup(s => s.GetByClubIdAsync(42)).ThrowsAsync(new KeyNotFoundException());
        var controller = new PlayerController(service.Object, _clubAccess);

        var result = await controller.GetByClub(42);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task MatchGetById_ReturnsMatch()
    {
        var match = new MatchDto { MatchId = 12, HomeClubId = 7, AwayClubId = 8 };
        var service = new Mock<IMatchService>();
        service.Setup(s => s.GetByIdAsync(12)).ReturnsAsync(match);
        var controller = new MatchController(service.Object, _clubAccess);

        var result = await controller.GetById(12);

        Assert.Same(match, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task MatchGetById_ReturnsNotFound()
    {
        var service = new Mock<IMatchService>();
        service.Setup(s => s.GetByIdAsync(42)).ReturnsAsync((MatchDto?)null);
        var controller = new MatchController(service.Object, _clubAccess);

        var result = await controller.GetById(42);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task MatchGetByClub_ReturnsNotFoundForUnknownClub()
    {
        var service = new Mock<IMatchService>();
        service.Setup(s => s.GetByClubIdAsync(42)).ThrowsAsync(new KeyNotFoundException());
        var controller = new MatchController(service.Object, _clubAccess);

        var result = await controller.GetByClubId(42);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task GoalGetById_ReturnsGoal()
    {
        var goal = new GoalDto { GoalId = 3, MatchId = 12, Minute = 60 };
        var service = new Mock<IGoalService>();
        service.Setup(s => s.GetByIdAsync(3)).ReturnsAsync(goal);
        var controller = new GoalController(service.Object, _clubAccess);

        var result = await controller.GetById(3);

        Assert.Same(goal, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task GoalGetByMatch_ReturnsNotFoundForUnknownMatch()
    {
        var service = new Mock<IGoalService>();
        service.Setup(s => s.GetByMatchIdAsync(42)).ThrowsAsync(new KeyNotFoundException());
        var controller = new GoalController(service.Object, _clubAccess);

        var result = await controller.GetByMatchId(42);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task StatisticsGetLeagueTable_ReturnsRankings()
    {
        LeagueTableEntryDto[] rankings = [new LeagueTableEntryDto { Position = 1 }];
        var service = new Mock<IStatisticsService>();
        service.Setup(s => s.GetLeagueTableAsync()).ReturnsAsync(rankings);
        var controller = new StatisticsController(service.Object);

        var result = await controller.GetLeagueTable();

        Assert.Same(rankings, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task StatisticsGetTopScorers_ReturnsBadRequestForInvalidLimit()
    {
        var service = new Mock<IStatisticsService>();
        service.Setup(s => s.GetTopScorersAsync(0)).ThrowsAsync(new ArgumentException());
        var controller = new StatisticsController(service.Object);

        var result = await controller.GetTopScorers(0);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UserGetById_ReturnsNotFound()
    {
        var service = new Mock<IUserService>();
        service.Setup(s => s.GetByIdAsync("unknown")).ReturnsAsync((UserDto?)null);
        var controller = new UserController(service.Object);

        var result = await controller.GetById("unknown");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UserUpdateRole_ReturnsNoContent()
    {
        var request = new UpdateUserRoleDto { Role = "Manager", ClubId = 7 };
        var service = new Mock<IUserService>();
        service.Setup(s => s.UpdateRoleAsync("user-1", request)).ReturnsAsync(true);
        var controller = new UserController(service.Object);

        var result = await controller.UpdateRole("user-1", request);

        Assert.IsType<NoContentResult>(result);
    }
}
