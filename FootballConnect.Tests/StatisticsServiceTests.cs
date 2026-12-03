using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;
using Match = FootballConnect.Models.Match;

namespace FootballConnect.Tests;

public class StatisticsServiceTests
{
    private readonly Mock<IStatisticsRepository> _repository = new();
    private readonly StatisticsService _service;

    public StatisticsServiceTests()
    {
        _service = new StatisticsService(_repository.Object);
    }

    [Fact]
    public async Task GetAllPlayerStatisticsAsync_ReturnsAllPlayers()
    {
        SetupPlayers(CreatePlayer(1, "James"), CreatePlayer(2, "Adam"));

        var result = await _service.GetAllPlayerStatisticsAsync();

        Assert.Equal(new[] { 1, 2 }, result.Select(player => player.PlayerId).Order());
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_ReturnsCorrectPlayer()
    {
        SetupPlayer(CreatePlayer(1, "James"));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.PlayerId);
        Assert.Equal("James Murphy", result.PlayerName);
        Assert.Equal("Dundalk FC", result.ClubName);
        Assert.Equal("Striker", result.Position);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_ReturnsNullForMissingPlayer()
    {
        _repository.Setup(repo => repo.GetPlayerWithGoalsAsync(999)).ReturnsAsync((Player?)null);

        Assert.Null(await _service.GetPlayerStatisticsAsync(999));
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_ReturnsZeroForPlayerWithoutGoals()
    {
        SetupPlayer(CreatePlayer(1, "James"));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(0, result.TotalGoals);
        Assert.Equal(0, result.MatchesScoredIn);
        Assert.Equal(0, result.FirstHalfGoals);
        Assert.Equal(0, result.SecondHalfGoals);
        Assert.Equal(0, result.StoppageTimeGoals);
        Assert.Empty(result.GoalsByClub);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_CalculatesTotalGoals()
    {
        SetupPlayer(CreatePlayer(1, "James",
            CreateGoal(1, 1, 23), CreateGoal(2, 1, 67), CreateGoal(3, 2, 89)));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalGoals);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_CountsUniqueMatches()
    {
        SetupPlayer(CreatePlayer(1, "James",
            CreateGoal(1, 1, 23), CreateGoal(2, 1, 67), CreateGoal(3, 2, 89)));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalGoals);
        Assert.Equal(2, result.MatchesScoredIn);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_CalculatesFirstHalfGoals()
    {
        SetupPlayer(CreatePlayer(1, "James",
            CreateGoal(1, 1, 15), CreateGoal(2, 1, 45), CreateGoal(3, 1, 67)));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(2, result.FirstHalfGoals);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_CalculatesSecondHalfGoals()
    {
        SetupPlayer(CreatePlayer(1, "James",
            CreateGoal(1, 1, 23), CreateGoal(2, 1, 46), CreateGoal(3, 1, 90)));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(2, result.SecondHalfGoals);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_CalculatesStoppageTimeGoals()
    {
        SetupPlayer(CreatePlayer(1, "James",
            CreateGoal(1, 1, 23),
            CreateGoal(2, 1, 45, stoppageTime: 2),
            CreateGoal(3, 1, 90, stoppageTime: 4)));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalGoals);
        Assert.Equal(2, result.StoppageTimeGoals);
        Assert.Equal(2, result.FirstHalfGoals);
        Assert.Equal(1, result.SecondHalfGoals);
    }

    [Theory]
    [InlineData(MatchStatus.InProgress)]
    [InlineData(MatchStatus.Cancelled)]
    [InlineData(MatchStatus.Scheduled)]
    public async Task GetPlayerStatisticsAsync_ExcludesUncompletedMatches(MatchStatus status)
    {
        SetupPlayer(CreatePlayer(1, "James", CreateGoal(1, 1, 23), CreateGoal(2, 2, 67, status: status)));

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.TotalGoals);
        Assert.Equal(1, result.MatchesScoredIn);
    }

    [Fact]
    public async Task GetPlayerStatisticsAsync_PreservesHistoricalClubGoals()
    {
        var player = CreatePlayer(1, "James",
            CreateGoal(1, 1, 23), CreateGoal(2, 1, 67), CreateGoal(3, 2, 89, clubId: 2));
        player.ClubId = 2;
        player.Club = new Club { ClubId = 2, Name = "Drogheda United" };
        SetupPlayer(player);

        var result = await _service.GetPlayerStatisticsAsync(1);

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalGoals);
        Assert.Equal(2, result.ClubId);
        Assert.Equal("Drogheda United", result.ClubName);
        Assert.Equal(new[] { (1, "Dundalk FC", 2), (2, "Drogheda United", 1) },
            result.GoalsByClub.Select(club => (club.ClubId, club.ClubName, club.TotalGoals)));
    }

    [Fact]
    public async Task GetTopScorersAsync_OrdersPlayersByGoals()
    {
        SetupPlayers(CreateScorer(1, "James", 2), CreateScorer(2, "Adam", 5), CreateScorer(3, "Sean", 3));

        var result = await _service.GetTopScorersAsync(10);

        Assert.Equal(new[] { (2, 5), (3, 3), (1, 2) },
            result.Select(player => (player.PlayerId, player.TotalGoals)));
    }

    [Fact]
    public async Task GetTopScorersAsync_ExcludesPlayersWithoutGoals()
    {
        SetupPlayers(CreateScorer(1, "James", 3), CreatePlayer(2, "Adam"));

        var result = await _service.GetTopScorersAsync(10);

        Assert.Equal(1, Assert.Single(result).PlayerId);
    }

    [Fact]
    public async Task GetTopScorersAsync_RespectsLimit()
    {
        SetupPlayers(CreateScorer(1, "James", 5), CreateScorer(2, "Adam", 4),
            CreateScorer(3, "Sean", 3), CreateScorer(4, "Jack", 2));

        var result = await _service.GetTopScorersAsync(2);

        Assert.Equal(new[] { 5, 4 }, result.Select(player => player.TotalGoals));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetTopScorersAsync_RejectsInvalidLimit(int limit)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetTopScorersAsync(limit));

        _repository.Verify(repo => repo.GetPlayersWithGoalsAsync(), Times.Never);
    }

    [Fact]
    public async Task GetTopScorersAsync_OrdersEqualGoalsAlphabetically()
    {
        SetupPlayers(CreateScorer(1, "Sean", 3), CreateScorer(2, "Adam", 3), CreateScorer(3, "James", 3));

        var result = await _service.GetTopScorersAsync(10);

        Assert.Equal(new[] { "Adam Murphy", "James Murphy", "Sean Murphy" },
            result.Select(player => player.PlayerName));
    }

    [Fact]
    public async Task GetTopScorersAsync_OrdersEqualGoalsAndNamesByPlayerId()
    {
        SetupPlayers(CreateScorer(2, "James", 3), CreateScorer(1, "James", 3));

        var result = await _service.GetTopScorersAsync(10);

        Assert.Equal(new[] { 1, 2 }, result.Select(player => player.PlayerId));
    }

    [Fact]
    public async Task GetTopScorersAsync_ReturnsEmptyListWhenNoGoalsExist()
    {
        SetupPlayers(CreatePlayer(1, "James"), CreatePlayer(2, "Adam"));

        Assert.Empty(await _service.GetTopScorersAsync(10));
    }

    private static Player CreatePlayer(int id, string firstName, params Goal[] goals)
    {
        var player = new Player
        {
            PlayerId = id,
            FirstName = firstName,
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1,
            Club = new Club { ClubId = 1, Name = "Dundalk FC" }
        };

        foreach (var goal in goals)
        {
            goal.PlayerId = id;
            goal.Player = player;
            player.Goals.Add(goal);
        }

        return player;
    }

    private static Player CreateScorer(int id, string firstName, int totalGoals)
    {
        var goals = Enumerable.Range(1, totalGoals).Select(number => CreateGoal(number, number, 23)).ToArray();
        return CreatePlayer(id, firstName, goals);
    }

    private static Goal CreateGoal(int goalId, int matchId, int minute,
        int stoppageTime = 0, MatchStatus status = MatchStatus.Completed, int clubId = 1)
    {
        return new Goal
        {
            GoalId = goalId,
            MatchId = matchId,
            ClubId = clubId,
            Minute = minute,
            StoppageTime = stoppageTime,
            Match = new Match { MatchId = matchId, HomeClubId = 1, AwayClubId = 2, Status = status },
            Club = new Club { ClubId = clubId, Name = clubId == 1 ? "Dundalk FC" : "Drogheda United" }
        };
    }

    private void SetupPlayer(Player player)
    {
        _repository.Setup(repo => repo.GetPlayerWithGoalsAsync(player.PlayerId)).ReturnsAsync(player);
    }

    private void SetupPlayers(params Player[] players)
    {
        _repository.Setup(repo => repo.GetPlayersWithGoalsAsync()).ReturnsAsync(players);
    }
}
