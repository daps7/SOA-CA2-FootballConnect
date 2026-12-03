using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;
using Match = FootballConnect.Models.Match;

namespace FootballConnect.Tests;

public class MatchServiceTests
{
    private static readonly DateTime FixtureDate = new(2026, 12, 5);
    private readonly Mock<IMatchRepository> _mockMatchRepository = new();
    private readonly Mock<IClubRepository> _mockClubRepository = new();
    private readonly MatchService _matchService;

    public MatchServiceTests()
    {
        _matchService = new MatchService(_mockMatchRepository.Object, _mockClubRepository.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllMatches()
    {
        var matches = new[]
        {
            new Match { MatchId = 1, HomeClubId = 1, AwayClubId = 2, Venue = "Oriel Park" },
            new Match { MatchId = 2, HomeClubId = 2, AwayClubId = 1, Venue = "Weavers Park" }
        };
        _mockMatchRepository.Setup(repo => repo.GetAllAsync()).ReturnsAsync(matches);

        var result = await _matchService.GetAllAsync();

        Assert.Collection(result,
            match => Assert.Equal("Oriel Park", match.Venue),
            match => Assert.Equal("Weavers Park", match.Venue));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectMatch()
    {
        SetUpExistingMatch();

        var result = await _matchService.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.MatchId);
        Assert.Equal("Oriel Park", result.Venue);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenMatchDoesNotExist()
    {
        _mockMatchRepository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Match?)null);

        Assert.Null(await _matchService.GetByIdAsync(999));
    }

    [Fact]
    public async Task CreateAsync_CreatesValidMatch()
    {
        SetUpClub(1, "Dundalk FC");
        SetUpClub(2, "Drogheda United");
        var dto = CreateRequest();
        _mockMatchRepository.Setup(repo => repo.AddAsync(It.IsAny<Match>()))
            .ReturnsAsync((Match match) =>
            {
                match.MatchId = 1;
                return match;
            });

        var result = await _matchService.CreateAsync(dto);

        Assert.Equal(1, result.MatchId);
        Assert.Equal("Dundalk FC", result.HomeClubName);
        Assert.Equal("Drogheda United", result.AwayClubName);
        Assert.Equal(MatchStatus.Scheduled, result.Status);
        Assert.Equal(0, result.HomeScore);
        Assert.Equal(0, result.AwayScore);
        _mockMatchRepository.Verify(repo => repo.AddAsync(It.IsAny<Match>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ThrowsExceptionWhenClubsAreTheSame()
    {
        var dto = CreateRequest();
        dto.AwayClubId = 1;

        await Assert.ThrowsAsync<ArgumentException>(() => _matchService.CreateAsync(dto));

        _mockMatchRepository.Verify(repo => repo.AddAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ThrowsExceptionWhenClubDoesNotExist()
    {
        var dto = CreateRequest();
        dto.AwayClubId = 999;
        SetUpClub(1);
        _mockClubRepository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Club?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _matchService.CreateAsync(dto));

        _mockMatchRepository.Verify(repo => repo.AddAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ThrowsExceptionWhenDateIsMissing()
    {
        var dto = CreateRequest();
        dto.MatchDate = null;
        SetUpClub(1);
        SetUpClub(2);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _matchService.CreateAsync(dto));

        Assert.Equal("Match date is required.", exception.Message);
        _mockMatchRepository.Verify(repo => repo.AddAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingMatch()
    {
        var match = SetUpExistingMatch();
        var dto = UpdateRequest();
        SetUpClub(1);
        SetUpClub(2);
        _mockMatchRepository.Setup(repo => repo.UpdateAsync(match)).Returns(Task.CompletedTask);

        var result = await _matchService.UpdateAsync(1, dto);

        Assert.True(result);
        Assert.Equal(MatchStatus.InProgress, match.Status);
        _mockMatchRepository.Verify(repo => repo.UpdateAsync(match), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseWhenMatchDoesNotExist()
    {
        _mockMatchRepository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Match?)null);

        Assert.False(await _matchService.UpdateAsync(999, UpdateRequest()));

        _mockMatchRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsExceptionWhenClubsAreTheSame()
    {
        SetUpExistingMatch();
        var dto = UpdateRequest();
        dto.AwayClubId = 1;

        await Assert.ThrowsAsync<ArgumentException>(() => _matchService.UpdateAsync(1, dto));

        _mockMatchRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsExceptionWhenClubDoesNotExist()
    {
        SetUpExistingMatch();
        var dto = UpdateRequest();
        dto.AwayClubId = 999;
        SetUpClub(1);
        _mockClubRepository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Club?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _matchService.UpdateAsync(1, dto));

        _mockMatchRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsExceptionWhenStatusIsInvalid()
    {
        SetUpExistingMatch();
        var dto = UpdateRequest();
        dto.Status = (MatchStatus)99;
        SetUpClub(1);
        SetUpClub(2);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _matchService.UpdateAsync(1, dto));

        Assert.Equal("Invalid match status.", exception.Message);
        _mockMatchRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_PreventsClubChangesAfterGoalsRecorded()
    {
        var match = SetUpExistingMatch();
        match.Goals.Add(new Goal { GoalId = 1, MatchId = 1, ClubId = 1, PlayerId = 1, Minute = 23 });
        var dto = UpdateRequest();
        dto.AwayClubId = 3;
        SetUpClub(1);
        SetUpClub(3);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _matchService.UpdateAsync(1, dto));

        Assert.Equal(2, match.AwayClubId);
        _mockMatchRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingMatch()
    {
        var match = SetUpExistingMatch();
        _mockMatchRepository.Setup(repo => repo.DeleteAsync(match)).Returns(Task.CompletedTask);

        Assert.True(await _matchService.DeleteAsync(1));

        _mockMatchRepository.Verify(repo => repo.DeleteAsync(match), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseWhenMatchDoesNotExist()
    {
        _mockMatchRepository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Match?)null);

        Assert.False(await _matchService.DeleteAsync(999));

        _mockMatchRepository.Verify(repo => repo.DeleteAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task GetByClubIdAsync_ReturnsClubMatches()
    {
        var matches = new[]
        {
            new Match { MatchId = 1, HomeClubId = 1, AwayClubId = 2 },
            new Match { MatchId = 2, HomeClubId = 3, AwayClubId = 1 }
        };
        SetUpClub(1);
        _mockMatchRepository.Setup(repo => repo.GetByClubIdAsync(1)).ReturnsAsync(matches);

        var result = await _matchService.GetByClubIdAsync(1);

        Assert.Collection(result,
            match => Assert.Equal(1, match.HomeClubId),
            match => Assert.Equal(1, match.AwayClubId));
        _mockMatchRepository.Verify(repo => repo.GetByClubIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetByClubIdAsync_ThrowsExceptionWhenClubDoesNotExist()
    {
        _mockClubRepository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Club?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _matchService.GetByClubIdAsync(999));

        _mockMatchRepository.Verify(repo => repo.GetByClubIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_CalculatesCorrectMatchScore()
    {
        var match = SetUpExistingMatch();
        match.Status = MatchStatus.Completed;
        match.Goals.Add(new Goal { GoalId = 1, MatchId = 1, ClubId = 1, Minute = 23 });
        match.Goals.Add(new Goal { GoalId = 2, MatchId = 1, ClubId = 2, Minute = 45 });
        match.Goals.Add(new Goal { GoalId = 3, MatchId = 1, ClubId = 1, Minute = 67 });

        var result = await _matchService.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(2, result.HomeScore);
        Assert.Equal(1, result.AwayScore);
    }

    private Match SetUpExistingMatch()
    {
        var match = new Match { MatchId = 1, HomeClubId = 1, AwayClubId = 2, Venue = "Oriel Park" };
        _mockMatchRepository.Setup(repo => repo.GetByIdAsync(1)).ReturnsAsync(match);

        return match;
    }

    private void SetUpClub(int id, string name = "")
    {
        _mockClubRepository.Setup(repo => repo.GetByIdAsync(id))
            .ReturnsAsync(new Club { ClubId = id, Name = name });
    }

    private static CreateMatchDto CreateRequest()
    {
        return new CreateMatchDto
        {
            HomeClubId = 1,
            AwayClubId = 2,
            MatchDate = FixtureDate,
            Venue = "Oriel Park"
        };
    }

    private static UpdateMatchDto UpdateRequest()
    {
        return new UpdateMatchDto
        {
            HomeClubId = 1,
            AwayClubId = 2,
            MatchDate = FixtureDate,
            Venue = "Oriel Park",
            Status = MatchStatus.InProgress
        };
    }
}
