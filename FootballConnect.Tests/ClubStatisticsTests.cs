using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;
using Match = FootballConnect.Models.Match;

namespace FootballConnect.Tests;

public class ClubStatisticsTests
{
    private readonly Mock<IStatisticsRepository> _repository = new(MockBehavior.Strict);
    private readonly StatisticsService _service;

    public ClubStatisticsTests()
    {
        _service = new StatisticsService(_repository.Object);
    }

    [Fact]
    public async Task GetAllClubStatisticsAsync_ReturnsAllClubs()
    {
        SetupClubs(CreateClub(1, "Dundalk FC"), CreateClub(2, "Drogheda United"));
        SetupMatches();

        var result = await _service.GetAllClubStatisticsAsync();

        Assert.Equal(new[] { 2, 1 }, result.Select(club => club.ClubId));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_ReturnsCorrectClub()
    {
        SetupDundalk();
        SetupMatches();

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.ClubId);
        Assert.Equal("Dundalk FC", result.ClubName);
    }

    [Fact]
    public async Task GetClubStatisticsAsync_ReturnsNullForMissingClub()
    {
        _repository.Setup(repo => repo.GetClubByIdAsync(999)).ReturnsAsync((Club?)null);

        Assert.Null(await _service.GetClubStatisticsAsync(999));
        _repository.Verify(repo => repo.GetCompletedMatchesAsync(), Times.Never);
    }

    [Fact]
    public async Task GetClubStatisticsAsync_ReturnsZeroWithoutMatches()
    {
        SetupDundalk();
        SetupMatches();

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((0, 0, 0, 0), (result.MatchesPlayed, result.Wins, result.Draws, result.Losses));
        Assert.Equal((0, 0, 0, 0), (result.GoalsFor, result.GoalsAgainst, result.GoalDifference, result.Points));
        Assert.Equal((0, 0, 0, 0.0), (result.HomeWins, result.AwayWins, result.CleanSheets, result.WinPercentage));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesHomeWin()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 3, 1));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((1, 1, 0, 3), (result.Wins, result.HomeWins, result.AwayWins, result.Points));
        Assert.Equal((3, 1), (result.GoalsFor, result.GoalsAgainst));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesAwayWin()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 2, 1, 0, 2));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((1, 0, 1, 3), (result.Wins, result.HomeWins, result.AwayWins, result.Points));
        Assert.Equal((2, 0), (result.GoalsFor, result.GoalsAgainst));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesDraw()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 2, 2));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((0, 1, 0, 1, 0), (result.Wins, result.Draws, result.Losses, result.Points, result.GoalDifference));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesLoss()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 0, 3));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((1, 0, -3), (result.Losses, result.Points, result.GoalDifference));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesTotalGoals()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 3, 1), CreateMatch(2, 2, 1, 2, 4), CreateMatch(3, 1, 2, 1, 1));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((8, 4), (result.GoalsFor, result.GoalsAgainst));
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesGoalDifference()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 3, 1), CreateMatch(2, 2, 1, 2, 4));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(4, result.GoalDifference);
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesWinPercentage()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 3, 1), CreateMatch(2, 2, 1, 0, 2), CreateMatch(3, 1, 2, 1, 1));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((3, 2, 1, 7), (result.MatchesPlayed, result.Wins, result.Draws, result.Points));
        Assert.Equal(66.67, result.WinPercentage);
    }

    [Fact]
    public async Task GetClubStatisticsAsync_CalculatesCleanSheets()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 3, 0), CreateMatch(2, 2, 1, 0, 2), CreateMatch(3, 1, 2, 1, 1), CreateMatch(4, 1, 2, 0, 0));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(3, result.CleanSheets);
    }

    [Fact]
    public async Task GetClubStatisticsAsync_ExcludesUnrelatedMatches()
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 2, 0), CreateMatch(2, 2, 3, 5, 1));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((1, 2, 3), (result.MatchesPlayed, result.GoalsFor, result.Points));
    }

    [Theory]
    [InlineData(MatchStatus.Scheduled)]
    [InlineData(MatchStatus.InProgress)]
    [InlineData(MatchStatus.Cancelled)]
    public async Task GetClubStatisticsAsync_ExcludesUncompletedMatches(MatchStatus status)
    {
        SetupDundalk();
        SetupMatches(CreateMatch(1, 1, 2, 2, 0), CreateMatch(2, 1, 2, 3, 1, status));

        var result = await _service.GetClubStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal((1, 1, 2, 3), (result.MatchesPlayed, result.Wins, result.GoalsFor, result.Points));
    }

    [Fact]
    public async Task GetLeagueTableAsync_OrdersClubsByPoints()
    {
        SetupThreeClubs();
        SetupMatches(CreateMatch(1, 1, 2, 3, 1), CreateMatch(2, 2, 3, 5, 0), CreateMatch(3, 3, 1, 1, 1));

        var table = await _service.GetLeagueTableAsync();

        Assert.Equal(new[] { (1, 4), (2, 3), (3, 1) }, table.Select(club => (club.ClubId, club.Points)));
    }

    [Fact]
    public async Task GetLeagueTableAsync_UsesGoalDifferenceTieBreaker()
    {
        SetupThreeClubs();
        SetupMatches(CreateMatch(1, 1, 3, 4, 0), CreateMatch(2, 2, 3, 5, 3));

        var table = (await _service.GetLeagueTableAsync()).Take(2);

        Assert.Equal(new[] { (1, 3, 4), (2, 3, 2) },
            table.Select(club => (club.ClubId, club.Points, club.GoalDifference)));
    }

    [Fact]
    public async Task GetLeagueTableAsync_UsesGoalsScoredTieBreaker()
    {
        SetupThreeClubs();
        SetupMatches(CreateMatch(1, 1, 3, 4, 2), CreateMatch(2, 2, 3, 2, 0));

        var table = (await _service.GetLeagueTableAsync()).Take(2);

        Assert.Equal(new[] { (1, 3, 2, 4), (2, 3, 2, 2) },
            table.Select(club => (club.ClubId, club.Points, club.GoalDifference, club.GoalsFor)));
    }

    [Fact]
    public async Task GetLeagueTableAsync_UsesAlphabeticalTieBreaker()
    {
        SetupClubs(CreateClub(1, "Shamrock Rovers"), CreateClub(2, "Dundalk FC"), CreateClub(3, "Bohemians"));
        SetupMatches();

        var table = await _service.GetLeagueTableAsync();

        Assert.Equal(new[] { "Bohemians", "Dundalk FC", "Shamrock Rovers" }, table.Select(club => club.ClubName));
    }

    [Fact]
    public async Task GetLeagueTableAsync_AssignsCorrectPositions()
    {
        SetupThreeClubs();
        SetupMatches(CreateMatch(1, 1, 2, 2, 0));

        var table = await _service.GetLeagueTableAsync();

        Assert.Equal(new[] { 1, 2, 3 }, table.Select(club => club.Position));
    }

    [Fact]
    public async Task GetLeagueTableAsync_ReturnsEmptyWithoutClubs()
    {
        SetupClubs();
        SetupMatches();

        Assert.Empty(await _service.GetLeagueTableAsync());
    }

    private static Club CreateClub(int id, string name)
    {
        return new Club { ClubId = id, Name = name, Location = name };
    }

    private static Match CreateMatch(int matchId, int homeClubId, int awayClubId,
        int homeScore, int awayScore, MatchStatus status = MatchStatus.Completed)
    {
        var match = new Match
        {
            MatchId = matchId,
            HomeClubId = homeClubId,
            AwayClubId = awayClubId,
            Status = status
        };

        for (var index = 0; index < homeScore; index++)
        {
            match.Goals.Add(new Goal { GoalId = index + 1, MatchId = matchId, ClubId = homeClubId, Minute = 23 });
        }

        for (var index = 0; index < awayScore; index++)
        {
            match.Goals.Add(new Goal { GoalId = homeScore + index + 1, MatchId = matchId, ClubId = awayClubId, Minute = 67 });
        }

        return match;
    }

    private void SetupDundalk()
    {
        _repository.Setup(repo => repo.GetClubByIdAsync(1)).ReturnsAsync(CreateClub(1, "Dundalk FC"));
    }

    private void SetupThreeClubs()
    {
        SetupClubs(CreateClub(1, "Dundalk FC"), CreateClub(2, "Drogheda United"), CreateClub(3, "Shamrock Rovers"));
    }

    private void SetupClubs(params Club[] clubs)
    {
        _repository.Setup(repo => repo.GetAllClubsAsync()).ReturnsAsync(clubs);
    }

    private void SetupMatches(params Match[] matches)
    {
        _repository.Setup(repo => repo.GetCompletedMatchesAsync()).ReturnsAsync(matches);
    }
}
