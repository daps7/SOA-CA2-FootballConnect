using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;
using Match = FootballConnect.Models.Match;

namespace FootballConnect.Tests;

public class GoalServiceTests
{
    private readonly Mock<IGoalRepository> _goals = new();
    private readonly Mock<IMatchRepository> _matches = new();
    private readonly Mock<IPlayerRepository> _players = new();
    private readonly GoalService _service;

    public GoalServiceTests()
    {
        _service = new GoalService(_goals.Object, _matches.Object, _players.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllGoals()
    {
        var goals = new[]
        {
            new Goal { GoalId = 1, MatchId = 1, PlayerId = 1, ClubId = 1, Minute = 23 },
            new Goal { GoalId = 2, MatchId = 1, PlayerId = 2, ClubId = 2, Minute = 67 }
        };
        _goals.Setup(repo => repo.GetAllAsync()).ReturnsAsync(goals);

        var result = await _service.GetAllAsync();

        Assert.Collection(result,
            goal => Assert.Equal(23, goal.Minute),
            goal => Assert.Equal(67, goal.Minute));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectGoal()
    {
        SetupExistingGoal();

        var result = await _service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.GoalId);
        Assert.Equal(23, result.Minute);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenGoalDoesNotExist()
    {
        _goals.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Goal?)null);

        Assert.Null(await _service.GetByIdAsync(999));
    }

    [Fact]
    public async Task CreateAsync_CreatesValidGoal()
    {
        SetupValidMatchAndPlayer();
        SetupGoalInsert();

        var result = await _service.CreateAsync(CreateRequest());

        Assert.Equal(1, result.GoalId);
        Assert.Equal(1, result.MatchId);
        Assert.Equal(1, result.PlayerId);
        Assert.Equal(1, result.ClubId);
        Assert.Equal("James Murphy", result.PlayerName);
        Assert.Equal("Dundalk FC", result.ClubName);
        Assert.Equal(23, result.Minute);
        Assert.Equal(0, result.StoppageTime);
        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ThrowsExceptionWhenMatchDoesNotExist()
    {
        var dto = CreateRequest();
        dto.MatchId = 999;
        _matches.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Match?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CreateAsync(dto));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ThrowsExceptionWhenPlayerDoesNotExist()
    {
        SetupValidMatchAndPlayer();
        var dto = CreateRequest();
        dto.PlayerId = 999;
        _players.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Player?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CreateAsync(dto));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Theory]
    [InlineData(MatchStatus.Scheduled)]
    [InlineData(MatchStatus.Completed)]
    [InlineData(MatchStatus.Cancelled)]
    public async Task CreateAsync_RejectsMatchNotInProgress(MatchStatus status)
    {
        SetupValidMatchAndPlayer(status);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(CreateRequest()));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsPlayerFromUnrelatedClub()
    {
        SetupValidMatchAndPlayer();
        var dto = CreateRequest();
        dto.PlayerId = 3;
        _players.Setup(repo => repo.GetByIdAsync(3))
            .ReturnsAsync(new Player { PlayerId = 3, ClubId = 3 });

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(dto));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidMinute()
    {
        SetupValidMatchAndPlayer();

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(CreateRequest(minute: 100)));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsNegativeStoppageTime()
    {
        SetupValidMatchAndPlayer();
        var dto = CreateRequest(minute: 90, stoppageTime: -2);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(dto));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidStoppageTime()
    {
        SetupValidMatchAndPlayer();
        var dto = CreateRequest(minute: 67, stoppageTime: 3);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(dto));

        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_AcceptsValidStoppageTime()
    {
        SetupValidMatchAndPlayer();
        SetupGoalInsert();

        var result = await _service.CreateAsync(CreateRequest(minute: 90, stoppageTime: 3));

        Assert.Equal(90, result.Minute);
        Assert.Equal(3, result.StoppageTime);
        _goals.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingGoal()
    {
        var goal = SetupExistingGoal();
        var dto = new UpdateGoalDto { PlayerId = 1, Minute = 25 };

        var result = await _service.UpdateAsync(1, dto);

        Assert.True(result);
        Assert.Equal(25, goal.Minute);
        _goals.Verify(repo => repo.UpdateAsync(goal), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseWhenGoalDoesNotExist()
    {
        _goals.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Goal?)null);
        var dto = new UpdateGoalDto { PlayerId = 1, Minute = 25 };

        Assert.False(await _service.UpdateAsync(999, dto));

        _goals.Verify(repo => repo.UpdateAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesGoalscorer()
    {
        SetupValidMatchAndPlayer();
        var goal = SetupExistingGoal();
        var replacement = new Player { PlayerId = 4, FirstName = "John", LastName = "Kelly", ClubId = 1 };
        _players.Setup(repo => repo.GetByIdAsync(4)).ReturnsAsync(replacement);
        var dto = new UpdateGoalDto { PlayerId = 4, Minute = 23 };

        var result = await _service.UpdateAsync(1, dto);

        Assert.True(result);
        Assert.Equal(4, goal.PlayerId);
        Assert.Same(replacement, goal.Player);
        Assert.Equal(1, goal.ClubId);
        _goals.Verify(repo => repo.UpdateAsync(goal), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_RejectsPlayerFromOpposingClub()
    {
        SetupValidMatchAndPlayer();
        var goal = SetupExistingGoal();
        _players.Setup(repo => repo.GetByIdAsync(2))
            .ReturnsAsync(new Player { PlayerId = 2, ClubId = 2 });
        var dto = new UpdateGoalDto { PlayerId = 2, Minute = 23 };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateAsync(1, dto));

        Assert.Equal(1, goal.PlayerId);
        Assert.Equal(1, goal.ClubId);
        _goals.Verify(repo => repo.UpdateAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_RejectsNonexistentPlayer()
    {
        SetupExistingGoal();
        _players.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Player?)null);
        var dto = new UpdateGoalDto { PlayerId = 999, Minute = 23 };

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateAsync(1, dto));

        _goals.Verify(repo => repo.UpdateAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_PreservesHistoricalScoringClub()
    {
        var goal = SetupExistingGoal();
        goal.Player = new Player { PlayerId = 1, ClubId = 2 };
        var dto = new UpdateGoalDto { PlayerId = 1, Minute = 25 };

        var result = await _service.UpdateAsync(1, dto);

        Assert.True(result);
        Assert.Equal(25, goal.Minute);
        Assert.Equal(2, goal.Player.ClubId);
        Assert.Equal(1, goal.ClubId);
        _goals.Verify(repo => repo.UpdateAsync(goal), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingGoal()
    {
        var goal = SetupExistingGoal();

        Assert.True(await _service.DeleteAsync(1));

        _goals.Verify(repo => repo.DeleteAsync(goal), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseWhenGoalDoesNotExist()
    {
        _goals.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Goal?)null);

        Assert.False(await _service.DeleteAsync(999));

        _goals.Verify(repo => repo.DeleteAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task GetByMatchIdAsync_ReturnsMatchGoals()
    {
        SetupValidMatchAndPlayer();
        var goals = new[]
        {
            new Goal { GoalId = 1, MatchId = 1, Minute = 23 },
            new Goal { GoalId = 2, MatchId = 1, Minute = 67 }
        };
        _goals.Setup(repo => repo.GetByMatchIdAsync(1)).ReturnsAsync(goals);

        var result = (await _service.GetByMatchIdAsync(1)).ToList();

        Assert.Equal(goals.Select(goal => goal.GoalId), result.Select(goal => goal.GoalId));
        Assert.All(result, goal => Assert.Equal(1, goal.MatchId));
        _goals.Verify(repo => repo.GetByMatchIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetByMatchIdAsync_RejectsNonexistentMatch()
    {
        _matches.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Match?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetByMatchIdAsync(999));

        _goals.Verify(repo => repo.GetByMatchIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetByPlayerIdAsync_ReturnsPlayerGoals()
    {
        SetupValidMatchAndPlayer();
        var goals = new[]
        {
            new Goal { GoalId = 1, PlayerId = 1, MatchId = 1 },
            new Goal { GoalId = 2, PlayerId = 1, MatchId = 2 }
        };
        _goals.Setup(repo => repo.GetByPlayerIdAsync(1)).ReturnsAsync(goals);

        var result = (await _service.GetByPlayerIdAsync(1)).ToList();

        Assert.Equal(goals.Select(goal => goal.GoalId), result.Select(goal => goal.GoalId));
        Assert.All(result, goal => Assert.Equal(1, goal.PlayerId));
        _goals.Verify(repo => repo.GetByPlayerIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetByPlayerIdAsync_RejectsNonexistentPlayer()
    {
        _players.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Player?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetByPlayerIdAsync(999));

        _goals.Verify(repo => repo.GetByPlayerIdAsync(It.IsAny<int>()), Times.Never);
    }

    private void SetupValidMatchAndPlayer(MatchStatus status = MatchStatus.InProgress)
    {
        var match = new Match { MatchId = 1, HomeClubId = 1, AwayClubId = 2, Status = status };
        var player = new Player
        {
            PlayerId = 1,
            FirstName = "James",
            LastName = "Murphy",
            ClubId = 1,
            Club = new Club { ClubId = 1, Name = "Dundalk FC" }
        };

        _matches.Setup(repo => repo.GetByIdAsync(1)).ReturnsAsync(match);
        _players.Setup(repo => repo.GetByIdAsync(1)).ReturnsAsync(player);
    }

    private Goal SetupExistingGoal()
    {
        var goal = new Goal { GoalId = 1, MatchId = 1, PlayerId = 1, ClubId = 1, Minute = 23 };
        _goals.Setup(repo => repo.GetByIdAsync(1)).ReturnsAsync(goal);
        return goal;
    }

    private void SetupGoalInsert()
    {
        _goals.Setup(repo => repo.AddAsync(It.IsAny<Goal>()))
            .ReturnsAsync((Goal goal) =>
            {
                goal.GoalId = 1;
                return goal;
            });
    }

    private static CreateGoalDto CreateRequest(int minute = 23, int stoppageTime = 0)
    {
        return new CreateGoalDto
        {
            MatchId = 1,
            PlayerId = 1,
            Minute = minute,
            StoppageTime = stoppageTime
        };
    }
}
