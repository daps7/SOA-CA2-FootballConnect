using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FootballConnect.Constants;
using FootballConnect.Data;
using FootballConnect.DTOs;
using FootballConnect.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FootballConnect.Tests;

public class ApiIntegrationTests : IAsyncLifetime
{
    private const string PlayerEmail = "player@example.com";
    private const string PlayerPassword = "Football123!";
    private readonly FootballConnectFactory _factory = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Register_ReturnsCreated()
    {
        var result = await RegisterPlayerAsync();

        Assert.Equal(PlayerEmail, result.Email);
        Assert.Equal(new[] { RoleNames.Player }, result.Roles);
        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Fact]
    public async Task Register_RejectsDuplicateEmail()
    {
        await RegisterPlayerAsync();

        using var response = await _client.PostAsJsonAsync("/api/auth/register", CreateRegistration());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_RejectsMismatchedPasswords()
    {
        var dto = CreateRegistration();
        dto.ConfirmPassword = "DifferentPassword123!";

        using var response = await _client.PostAsJsonAsync("/api/auth/register", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsTokenForValidCredentials()
    {
        var registered = await RegisterPlayerAsync();

        var result = await LoginAsync(PlayerEmail, PlayerPassword);

        Assert.Equal(registered.UserId, result.UserId);
        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Fact]
    public async Task Login_RejectsIncorrectPassword()
    {
        await RegisterPlayerAsync();
        var dto = new LoginDto { Email = PlayerEmail, Password = "IncorrectPassword123!" };

        using var response = await _client.PostAsJsonAsync("/api/auth/login", dto);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetClubs_RejectsUnauthenticatedRequest()
    {
        using var response = await _client.GetAsync("/api/clubs");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetClubs_RejectsInvalidToken()
    {
        SetToken("invalid-test-token");

        using var response = await _client.GetAsync("/api/clubs");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetClubs_AllowsAuthenticatedPlayer()
    {
        SetToken((await RegisterPlayerAsync()).Token);

        using var response = await _client.GetAsync("/api/clubs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateClub_RejectsPlayer()
    {
        SetToken((await RegisterPlayerAsync()).Token);
        var dto = new CreateClubDto { Name = "Dundalk FC", Location = "Dundalk" };

        using var response = await _client.PostAsJsonAsync("/api/clubs", dto);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateClub_AllowsAdministrator()
    {
        await AuthenticateAdminAsync();

        var club = await CreateClubAsync("Dundalk FC", "Dundalk");

        Assert.True(club.ClubId > 0);
        Assert.Equal("Dundalk FC", club.Name);
    }

    [Fact]
    public async Task GetClub_ReturnsPersistedClub()
    {
        await AuthenticateAdminAsync();
        var club = await CreateClubAsync("Dundalk FC", "Dundalk");

        using var response = await _client.GetAsync($"/api/clubs/{club.ClubId}");
        var result = await ReadResponseAsync<ClubDto>(response, HttpStatusCode.OK);

        Assert.Equal(club.ClubId, result.ClubId);
        Assert.Equal(club.Name, result.Name);
        Assert.Equal(club.Location, result.Location);
    }

    [Fact]
    public async Task CreateClub_RejectsInvalidData()
    {
        await AuthenticateAdminAsync();

        using var response = await _client.PostAsJsonAsync("/api/clubs", new CreateClubDto());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_RejectsPlayer()
    {
        SetToken((await RegisterPlayerAsync()).Token);

        using var response = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateClub_AllowsOwnClubManager()
    {
        await AuthenticateAdminAsync();
        var club = await CreateClubAsync("Dundalk FC", "Dundalk");
        var manager = await CreateManagerAsync(club.ClubId);
        SetToken(manager.Token);
        var dto = new UpdateClubDto { Name = club.Name, Location = "Oriel Park" };

        using var response = await _client.PutAsJsonAsync($"/api/clubs/{club.ClubId}", dto);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await _client.GetFromJsonAsync<ClubDto>($"/api/clubs/{club.ClubId}");
        Assert.NotNull(updated);
        Assert.Equal("Oriel Park", updated.Location);
    }

    [Fact]
    public async Task UpdateClub_RejectsUnrelatedManager()
    {
        await AuthenticateAdminAsync();
        var ownClub = await CreateClubAsync("Dundalk FC", "Dundalk");
        var otherClub = await CreateClubAsync("Drogheda United", "Drogheda");
        var manager = await CreateManagerAsync(ownClub.ClubId);
        SetToken(manager.Token);
        var dto = new UpdateClubDto { Name = "Modified Club", Location = "Modified Location" };

        using var response = await _client.PutAsJsonAsync($"/api/clubs/{otherClub.ClubId}", dto);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var unchanged = await _client.GetFromJsonAsync<ClubDto>($"/api/clubs/{otherClub.ClubId}");
        Assert.NotNull(unchanged);
        Assert.Equal(otherClub.Name, unchanged.Name);
        Assert.Equal(otherClub.Location, unchanged.Location);
    }

    [Fact]
    public async Task RoleChange_InvalidatesPreviousJwt()
    {
        var player = await RegisterPlayerAsync();
        SetToken(player.Token);
        using var originalResponse = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, originalResponse.StatusCode);

        await AuthenticateAdminAsync();
        var club = await CreateClubAsync("Dundalk FC", "Dundalk");
        await AssignManagerRoleAsync(player.UserId, club.ClubId);

        SetToken(player.Token);
        using var staleResponse = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, staleResponse.StatusCode);

        var updated = await LoginAsync(PlayerEmail, PlayerPassword);
        Assert.Equal(new[] { RoleNames.Manager }, updated.Roles);
        Assert.Equal(club.ClubId, updated.ClubId);

        SetToken(updated.Token);
        using var freshResponse = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, freshResponse.StatusCode);
    }

    [Fact]
    public async Task PlayerStatistics_CountsCompletedGoalsForTheirHistoricalClubs()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var oldClub = new Club { Name = "Dundalk FC", Location = "Dundalk" };
        var currentClub = new Club { Name = "Drogheda United", Location = "Drogheda" };
        var scorer = new Player { FirstName = "James", LastName = "Murphy", Position = "Striker", Club = currentClub };
        var otherScorer = new Player { FirstName = "Adam", LastName = "Kelly", Club = oldClub };
        var goalless = new Player { FirstName = "John", LastName = "Ryan", Club = currentClub };
        var completed = new Match { HomeClub = oldClub, AwayClub = currentClub, Status = MatchStatus.Completed };
        var live = new Match { HomeClub = oldClub, AwayClub = currentClub, Status = MatchStatus.InProgress };
        context.Players.Add(goalless);
        context.Goals.AddRange(
            new Goal { Player = scorer, Club = oldClub, Match = completed, Minute = 23 },
            new Goal { Player = scorer, Club = oldClub, Match = completed, Minute = 45, StoppageTime = 2 },
            new Goal { Player = scorer, Club = currentClub, Match = completed, Minute = 67 },
            new Goal { Player = scorer, Club = currentClub, Match = live, Minute = 90, StoppageTime = 3 },
            new Goal { Player = otherScorer, Club = oldClub, Match = completed, Minute = 25 });
        await context.SaveChangesAsync();

        SetToken((await RegisterPlayerAsync()).Token);

        using var allResponse = await _client.GetAsync("/api/statistics/players");
        var all = await ReadResponseAsync<PlayerStatisticsDto[]>(allResponse, HttpStatusCode.OK);
        Assert.Equal(new[] { scorer.PlayerId, otherScorer.PlayerId, goalless.PlayerId }, all.Select(player => player.PlayerId));
        Assert.Equal(0, all[2].TotalGoals);
        Assert.Empty(all[2].GoalsByClub);

        using var playerResponse = await _client.GetAsync($"/api/statistics/players/{scorer.PlayerId}");
        var statistics = await ReadResponseAsync<PlayerStatisticsDto>(playerResponse, HttpStatusCode.OK);
        Assert.Equal(currentClub.ClubId, statistics.ClubId);
        Assert.Equal(3, statistics.TotalGoals);
        Assert.Equal(1, statistics.MatchesScoredIn);
        Assert.Equal(2, statistics.FirstHalfGoals);
        Assert.Equal(1, statistics.SecondHalfGoals);
        Assert.Equal(1, statistics.StoppageTimeGoals);
        Assert.Equal(new[] { (oldClub.ClubId, oldClub.Name, 2), (currentClub.ClubId, currentClub.Name, 1) },
            statistics.GoalsByClub.Select(club => (club.ClubId, club.ClubName, club.TotalGoals)));

        using var leaderboardResponse = await _client.GetAsync("/api/statistics/top-scorers");
        var leaderboard = await ReadResponseAsync<PlayerStatisticsDto[]>(leaderboardResponse, HttpStatusCode.OK);
        Assert.Equal(new[] { scorer.PlayerId, otherScorer.PlayerId }, leaderboard.Select(player => player.PlayerId));

        using var limitedResponse = await _client.GetAsync("/api/statistics/top-scorers?limit=1");
        var limited = await ReadResponseAsync<PlayerStatisticsDto[]>(limitedResponse, HttpStatusCode.OK);
        Assert.Equal(scorer.PlayerId, Assert.Single(limited).PlayerId);
    }

    [Theory]
    [InlineData("/api/statistics/players", false, HttpStatusCode.Unauthorized)]
    [InlineData("/api/statistics/players/999", true, HttpStatusCode.NotFound)]
    [InlineData("/api/statistics/top-scorers?limit=0", true, HttpStatusCode.BadRequest)]
    [InlineData("/api/statistics/top-scorers?limit=101", true, HttpStatusCode.BadRequest)]
    public async Task PlayerStatistics_ReturnsExpectedError(string route, bool authenticated, HttpStatusCode status)
    {
        if (authenticated)
        {
            SetToken((await RegisterPlayerAsync()).Token);
        }

        using var response = await _client.GetAsync(route);

        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public async Task ClubStatistics_ReflectsCompletedResultsAndRecalculatesStandings()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var dundalk = new Club { Name = "Dundalk FC" };
        var drogheda = new Club { Name = "Drogheda United" };
        var shelbourne = new Club { Name = "Shelbourne" };
        var scorer = new Player { FirstName = "James", LastName = "Murphy", Club = dundalk };
        var homeWin = new Match { HomeClub = dundalk, AwayClub = drogheda, Status = MatchStatus.Completed };
        var awayDraw = new Match { HomeClub = drogheda, AwayClub = dundalk, Status = MatchStatus.Completed };
        var live = new Match { HomeClub = dundalk, AwayClub = shelbourne, Status = MatchStatus.InProgress };
        context.Matches.Add(awayDraw);
        context.Goals.AddRange(
            new Goal { Match = homeWin, Club = dundalk, Player = scorer, Minute = 23 },
            new Goal { Match = homeWin, Club = dundalk, Player = scorer, Minute = 67 },
            new Goal { Match = live, Club = dundalk, Player = scorer, Minute = 34 });
        await context.SaveChangesAsync();

        SetToken((await RegisterPlayerAsync()).Token);

        using var allResponse = await _client.GetAsync("/api/statistics/clubs");
        var all = await ReadResponseAsync<ClubStatisticsDto[]>(allResponse, HttpStatusCode.OK);
        Assert.Equal(3, all.Length);
        var inactive = Assert.Single(all, club => club.ClubId == shelbourne.ClubId);
        Assert.Equal(0, inactive.MatchesPlayed);
        Assert.Equal(0, inactive.Points);
        Assert.Equal(0, inactive.WinPercentage);

        using var clubResponse = await _client.GetAsync($"/api/statistics/clubs/{dundalk.ClubId}");
        var club = await ReadResponseAsync<ClubStatisticsDto>(clubResponse, HttpStatusCode.OK);
        Assert.Equal((2, 1, 1, 0), (club.MatchesPlayed, club.Wins, club.Draws, club.Losses));
        Assert.Equal((2, 0, 2, 4), (club.GoalsFor, club.GoalsAgainst, club.GoalDifference, club.Points));
        Assert.Equal((1, 0, 2, 50.0), (club.HomeWins, club.AwayWins, club.CleanSheets, club.WinPercentage));

        using var tableResponse = await _client.GetAsync("/api/statistics/league-table");
        var table = await ReadResponseAsync<LeagueTableEntryDto[]>(tableResponse, HttpStatusCode.OK);
        Assert.Equal(new[] { (1, dundalk.ClubId, 4), (2, drogheda.ClubId, 1), (3, shelbourne.ClubId, 0) },
            table.Select(entry => (entry.Position, entry.ClubId, entry.Points)));
        Assert.Equal((1, 2, -2), (table[1].Losses, table[1].GoalsAgainst, table[1].GoalDifference));

        live.Status = MatchStatus.Completed;
        await context.SaveChangesAsync();

        using var refreshedResponse = await _client.GetAsync("/api/statistics/league-table");
        var refreshed = await ReadResponseAsync<LeagueTableEntryDto[]>(refreshedResponse, HttpStatusCode.OK);
        Assert.Equal(7, refreshed[0].Points);
        Assert.Equal(3, refreshed[0].GoalsFor);
    }

    [Theory]
    [InlineData("/api/statistics/league-table", false, HttpStatusCode.Unauthorized)]
    [InlineData("/api/statistics/clubs/999", true, HttpStatusCode.NotFound)]
    public async Task ClubStatistics_ReturnsExpectedError(string route, bool authenticated, HttpStatusCode status)
    {
        if (authenticated)
        {
            SetToken((await RegisterPlayerAsync()).Token);
        }

        using var response = await _client.GetAsync(route);

        Assert.Equal(status, response.StatusCode);
    }

    [Theory]
    [InlineData(MatchStatus.Scheduled, MatchStatus.Scheduled, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.Scheduled, MatchStatus.InProgress, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.Scheduled, MatchStatus.Completed, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Scheduled, MatchStatus.Cancelled, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.InProgress, MatchStatus.Scheduled, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.InProgress, MatchStatus.InProgress, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.InProgress, MatchStatus.Completed, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.InProgress, MatchStatus.Cancelled, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.Completed, MatchStatus.Scheduled, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Completed, MatchStatus.InProgress, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Completed, MatchStatus.Completed, HttpStatusCode.NoContent)]
    [InlineData(MatchStatus.Completed, MatchStatus.Cancelled, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Cancelled, MatchStatus.Scheduled, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Cancelled, MatchStatus.InProgress, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Cancelled, MatchStatus.Completed, HttpStatusCode.Conflict)]
    [InlineData(MatchStatus.Cancelled, MatchStatus.Cancelled, HttpStatusCode.NoContent)]
    public async Task UpdateMatch_EnforcesStatusTransitions(
        MatchStatus currentStatus, MatchStatus requestedStatus, HttpStatusCode expected)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var match = new Match
        {
            HomeClub = new Club { Name = "Dundalk FC" },
            AwayClub = new Club { Name = "Drogheda United" },
            MatchDate = new DateTime(2026, 12, 5),
            Venue = "Oriel Park",
            Status = currentStatus
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();
        await AuthenticateAdminAsync();

        var route = $"/api/matches/{match.MatchId}";
        var update = new UpdateMatchDto
        {
            HomeClubId = match.HomeClubId,
            AwayClubId = match.AwayClubId,
            MatchDate = match.MatchDate.AddDays(1),
            Venue = "Updated Venue",
            Status = requestedStatus
        };

        using var response = await _client.PutAsJsonAsync(route, update);

        Assert.Equal(expected, response.StatusCode);
        var persisted = await _client.GetFromJsonAsync<MatchDto>(route);
        Assert.NotNull(persisted);
        var accepted = expected == HttpStatusCode.NoContent;
        Assert.Equal(accepted ? requestedStatus : currentStatus, persisted.Status);
        Assert.Equal(accepted ? update.Venue : match.Venue, persisted.Venue);
        Assert.Equal(accepted ? update.MatchDate : match.MatchDate, persisted.MatchDate);
    }

    [Fact]
    public async Task DeleteMatch_RejectsManagerWhenScheduledMatchHasGoals()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var home = new Club { Name = "Dundalk FC" };
        var match = new Match { HomeClub = home, AwayClub = new Club { Name = "Drogheda United" } };
        context.Goals.Add(new Goal
        {
            Match = match,
            Club = home,
            Player = new Player { FirstName = "James", LastName = "Murphy", Club = home },
            Minute = 23
        });
        await context.SaveChangesAsync();
        await AuthenticateAdminAsync();
        SetToken((await CreateManagerAsync(home.ClubId)).Token);

        var route = $"/api/matches/{match.MatchId}";
        using var response = await _client.DeleteAsync(route);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var persisted = await _client.GetFromJsonAsync<MatchDto>(route);
        Assert.NotNull(persisted);
        Assert.Equal(1, persisted.HomeScore);
    }

    private static RegisterDto CreateRegistration() => new()
    {
        FirstName = "James",
        LastName = "Murphy",
        Email = PlayerEmail,
        Password = PlayerPassword,
        ConfirmPassword = PlayerPassword
    };

    private async Task<AuthResponseDto> RegisterPlayerAsync()
    {
        using var response = await _client.PostAsJsonAsync("/api/auth/register", CreateRegistration());
        return await ReadResponseAsync<AuthResponseDto>(response, HttpStatusCode.Created);
    }

    private async Task<AuthResponseDto> LoginAsync(string email, string password)
    {
        using var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto { Email = email, Password = password });
        return await ReadResponseAsync<AuthResponseDto>(response, HttpStatusCode.OK);
    }

    private async Task AuthenticateAdminAsync()
    {
        var admin = await LoginAsync(FootballConnectFactory.AdminEmail, FootballConnectFactory.AdminPassword);
        Assert.Contains(RoleNames.Admin, admin.Roles);
        SetToken(admin.Token);
    }

    private async Task<ClubDto> CreateClubAsync(string name, string location)
    {
        using var response = await _client.PostAsJsonAsync("/api/clubs",
            new CreateClubDto { Name = name, Location = location });
        return await ReadResponseAsync<ClubDto>(response, HttpStatusCode.Created);
    }

    private async Task<AuthResponseDto> CreateManagerAsync(int clubId)
    {
        var player = await RegisterPlayerAsync();
        await AssignManagerRoleAsync(player.UserId, clubId);
        return await LoginAsync(PlayerEmail, PlayerPassword);
    }

    private async Task AssignManagerRoleAsync(string userId, int clubId)
    {
        var dto = new UpdateUserRoleDto { Role = RoleNames.Manager, ClubId = clubId };
        using var response = await _client.PutAsJsonAsync($"/api/users/{userId}/role", dto);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private void SetToken(string token)
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<T> ReadResponseAsync<T>(HttpResponseMessage response, HttpStatusCode expected)
        where T : class
    {
        Assert.Equal(expected, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(result);
        return result;
    }
}
