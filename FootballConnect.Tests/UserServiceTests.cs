using FootballConnect.Constants;
using FootballConnect.Data;
using FootballConnect.DTOs;
using FootballConnect.Models;
using FootballConnect.Repositories;
using FootballConnect.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FootballConnect.Tests;

public class UserServiceTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private ServiceProvider _serviceProvider = null!;
    private IServiceScope _scope = null!;
    private ApplicationDbContext _context = null!;
    private UserManager<ApplicationUser> _userManager = null!;
    private UserService _userService = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        _serviceProvider = services.BuildServiceProvider();
        _scope = _serviceProvider.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        _userManager = _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        _userService = new UserService(
            _userManager, new ClubRepository(_context), new PlayerRepository(_context), _context);

        await _context.Database.EnsureCreatedAsync();
        await IdentitySeeder.SeedRolesAsync(_scope.ServiceProvider);
        await SeedFootballDataAsync();
    }

    public async Task DisposeAsync()
    {
        _scope?.Dispose();
        if (_serviceProvider is not null)
        {
            await _serviceProvider.DisposeAsync();
        }

        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllUsers()
    {
        var first = await CreateUserAsync("first@example.com");
        var second = await CreateUserAsync("second@example.com");

        var result = await _userService.GetAllAsync();

        Assert.Equal(new[] { first.Email, second.Email }, result.Select(user => user.Email).Order());
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectUser()
    {
        var user = await CreateUserAsync("test@example.com");

        var result = await _userService.GetByIdAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(new[] { RoleNames.Player }, result.Roles);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullForMissingUser()
    {
        Assert.Null(await _userService.GetByIdAsync("nonexistent-user"));
    }

    [Fact]
    public async Task UpdateRoleAsync_ReturnsFalseForMissingUser()
    {
        Assert.False(await _userService.UpdateRoleAsync("nonexistent-user", ManagerRole()));
    }

    [Fact]
    public async Task UpdateRoleAsync_AssignsManagerRole()
    {
        var user = await CreateUserAsync("manager@example.com");

        Assert.True(await _userService.UpdateRoleAsync(user.Id, ManagerRole()));

        var persisted = await GetPersistedUserAsync(user.Id);
        Assert.Equal(1, persisted.ClubId);
        Assert.Null(persisted.PlayerId);
        Assert.Equal(new[] { RoleNames.Manager }, await _userManager.GetRolesAsync(persisted));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsManagerWithoutClub()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Manager };

        await Assert.ThrowsAsync<ArgumentException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsNonexistentClub()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = ManagerRole(999);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsManagerWithPlayerId()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Manager, ClubId = 1, PlayerId = 1 };

        await Assert.ThrowsAsync<ArgumentException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsInvalidRole()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = new UpdateUserRoleDto { Role = "InvalidRole" };

        await Assert.ThrowsAsync<ArgumentException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsNonexistentPlayer()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Player, PlayerId = 999 };

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsPlayerWithClubId()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Player, ClubId = 1 };

        await Assert.ThrowsAsync<ArgumentException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsAdminWithClub()
    {
        var user = await CreateUserAsync("test@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Admin, ClubId = 1 };

        await Assert.ThrowsAsync<ArgumentException>(() => _userService.UpdateRoleAsync(user.Id, dto));
    }

    [Fact]
    public async Task UpdateRoleAsync_ProtectsAdministrator()
    {
        var user = await CreateUserAsync("admin@example.com", RoleNames.Admin);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _userService.UpdateRoleAsync(user.Id, new UpdateUserRoleDto { Role = RoleNames.Player }));

        var persisted = await GetPersistedUserAsync(user.Id);
        Assert.Equal(new[] { RoleNames.Admin }, await _userManager.GetRolesAsync(persisted));
    }

    [Fact]
    public async Task UpdateRoleAsync_LinksAccountToPlayer()
    {
        var user = await CreateUserAsync("player@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Player, PlayerId = 1 };

        Assert.True(await _userService.UpdateRoleAsync(user.Id, dto));

        var persisted = await GetPersistedUserAsync(user.Id);
        Assert.Equal(1, persisted.PlayerId);
        Assert.Null(persisted.ClubId);
        Assert.Equal(new[] { RoleNames.Player }, await _userManager.GetRolesAsync(persisted));
    }

    [Fact]
    public async Task UpdateRoleAsync_RejectsDuplicatePlayerLink()
    {
        var first = await CreateUserAsync("first@example.com");
        var second = await CreateUserAsync("second@example.com");
        var dto = new UpdateUserRoleDto { Role = RoleNames.Player, PlayerId = 1 };
        Assert.True(await _userService.UpdateRoleAsync(first.Id, dto));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _userService.UpdateRoleAsync(second.Id, dto));

        Assert.Equal(1, (await GetPersistedUserAsync(first.Id)).PlayerId);
        Assert.Null((await GetPersistedUserAsync(second.Id)).PlayerId);
    }

    [Fact]
    public async Task UpdateRoleAsync_PromotesUserToAdmin()
    {
        var user = await CreateUserAsync("newadmin@example.com");

        Assert.True(await _userService.UpdateRoleAsync(user.Id, new UpdateUserRoleDto { Role = RoleNames.Admin }));

        var persisted = await GetPersistedUserAsync(user.Id);
        Assert.Equal(new[] { RoleNames.Admin }, await _userManager.GetRolesAsync(persisted));
        Assert.Null(persisted.ClubId);
        Assert.Null(persisted.PlayerId);
    }

    [Fact]
    public async Task UpdateRoleAsync_ClearsClubWhenDemoted()
    {
        var user = await CreateUserAsync("manager@example.com");
        Assert.True(await _userService.UpdateRoleAsync(user.Id, ManagerRole()));

        Assert.True(await _userService.UpdateRoleAsync(user.Id, new UpdateUserRoleDto { Role = RoleNames.Player }));

        var persisted = await GetPersistedUserAsync(user.Id);
        Assert.Null(persisted.ClubId);
        Assert.Equal(new[] { RoleNames.Player }, await _userManager.GetRolesAsync(persisted));
    }

    [Fact]
    public async Task UpdateRoleAsync_UpdatesSecurityStamp()
    {
        var user = await CreateUserAsync("manager@example.com");
        var originalStamp = await _userManager.GetSecurityStampAsync(user);

        Assert.True(await _userService.UpdateRoleAsync(user.Id, ManagerRole()));

        var persisted = await GetPersistedUserAsync(user.Id);
        var newStamp = await _userManager.GetSecurityStampAsync(persisted);
        Assert.False(string.IsNullOrWhiteSpace(newStamp));
        Assert.NotEqual(originalStamp, newStamp);
    }

    private async Task SeedFootballDataAsync()
    {
        _context.Clubs.Add(new Club { ClubId = 1, Name = "Dundalk FC", Location = "Dundalk" });
        _context.Players.Add(new Player
        {
            PlayerId = 1,
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1
        });

        await _context.SaveChangesAsync();
    }

    private async Task<ApplicationUser> CreateUserAsync(string email, string role = RoleNames.Player)
    {
        var user = new ApplicationUser
        {
            FirstName = "Test",
            LastName = "User",
            Email = email,
            UserName = email
        };

        var creation = await _userManager.CreateAsync(user, "Football123!");
        Assert.True(creation.Succeeded, string.Join(", ", creation.Errors.Select(error => error.Description)));

        var assignment = await _userManager.AddToRoleAsync(user, role);
        Assert.True(assignment.Succeeded, string.Join(", ", assignment.Errors.Select(error => error.Description)));

        return user;
    }

    private async Task<ApplicationUser> GetPersistedUserAsync(string id)
    {
        _context.ChangeTracker.Clear();
        var user = await _userManager.FindByIdAsync(id);
        Assert.NotNull(user);

        return user;
    }

    private static UpdateUserRoleDto ManagerRole(int clubId = 1)
    {
        return new UpdateUserRoleDto { Role = RoleNames.Manager, ClubId = clubId };
    }
}
