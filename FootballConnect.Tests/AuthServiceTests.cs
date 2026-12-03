using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FootballConnect.Constants;
using FootballConnect.Data;
using FootballConnect.DTOs;
using FootballConnect.Models;
using FootballConnect.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace FootballConnect.Tests;

public class AuthServiceTests : IAsyncLifetime
{
    private const string Email = "james@example.com";
    private const string Password = "Football123!";
    private const string SecurityStamp = "test-security-stamp";
    private const string Issuer = "FootballConnect";
    private const string Audience = "FootballConnectClient";
    private static readonly SymmetricSecurityKey SigningKey = new(
        Encoding.UTF8.GetBytes("FootballConnect-Unit-Testing-Key-Only-123456789"));

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ApplicationDbContext _context;
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<SignInManager<ApplicationUser>> _signInManager;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _userManager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);

        _signInManager = new Mock<SignInManager<ApplicationUser>>(
            _userManager.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            Options.Create(new IdentityOptions()),
            Mock.Of<ILogger<SignInManager<ApplicationUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<ApplicationUser>>());

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:ExpirationMinutes"] = "60"
            })
            .Build();

        _context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

        _service = new AuthService(
            _userManager.Object, _signInManager.Object, _context, configuration,
            new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256));
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task RegisterAsync_CreatesValidUser()
    {
        var dto = CreateRegistration();
        SetupSuccessfulRegistration();

        var result = await _service.RegisterAsync(dto);

        Assert.Equal(dto.FirstName, result.FirstName);
        Assert.Equal(dto.LastName, result.LastName);
        Assert.Equal(dto.Email, result.Email);
        Assert.False(string.IsNullOrEmpty(result.Token));
        _userManager.Verify(manager => manager.CreateAsync(
            It.Is<ApplicationUser>(user => user.Email == dto.Email && user.UserName == dto.Email),
            dto.Password), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateEmail()
    {
        _userManager.Setup(manager => manager.FindByEmailAsync(Email)).ReturnsAsync(CreateUser());

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.RegisterAsync(CreateRegistration()));

        Assert.Equal("An account with this email already exists.", exception.Message);
        _userManager.Verify(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_RejectsFailedAccountCreation()
    {
        _userManager.Setup(manager => manager.FindByEmailAsync(Email)).ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), Password))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Password validation failed." }));

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.RegisterAsync(CreateRegistration()));

        Assert.Equal("Password validation failed.", exception.Message);
        _userManager.Verify(manager => manager.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_AssignsDefaultPlayerRole()
    {
        SetupSuccessfulRegistration();

        var result = await _service.RegisterAsync(CreateRegistration());

        Assert.Equal(new[] { RoleNames.Player }, result.Roles);
        Assert.Null(result.ClubId);
        Assert.Null(result.PlayerId);
        _userManager.Verify(manager => manager.AddToRoleAsync(
            It.IsAny<ApplicationUser>(), RoleNames.Player), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_RollsBackFailedRoleAssignment()
    {
        SetupSuccessfulRegistration();
        _userManager.Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), Password))
            .Returns(async (ApplicationUser user, string _) =>
            {
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                return IdentityResult.Success;
            });
        _userManager.Setup(manager => manager.AddToRoleAsync(It.IsAny<ApplicationUser>(), RoleNames.Player))
            .Returns(async () =>
            {
                Assert.True(await _context.Users.AsNoTracking().AnyAsync(user => user.Email == Email));
                return IdentityResult.Failed(new IdentityError { Description = "Role assignment failed." });
            });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegisterAsync(CreateRegistration()));

        Assert.Equal("Failed to assign user role.", exception.Message);
        Assert.False(await _context.Users.AsNoTracking().AnyAsync(user => user.Email == Email));
    }

    [Fact]
    public async Task LoginAsync_ReturnsTokenForValidCredentials()
    {
        var user = SetupLogin(RoleNames.Player);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        Assert.Equal(Email, result.Email);
        Assert.False(string.IsNullOrEmpty(result.Token));
        _signInManager.Verify(manager => manager.CheckPasswordSignInAsync(user, Password, true), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_RejectsIncorrectPassword()
    {
        SetupLogin(RoleNames.Player, SignInResult.Failed);

        Assert.Null(await _service.LoginAsync(CreateLogin()));
    }

    [Fact]
    public async Task LoginAsync_RejectsNonexistentUser()
    {
        _userManager.Setup(manager => manager.FindByEmailAsync(Email)).ReturnsAsync((ApplicationUser?)null);

        Assert.Null(await _service.LoginAsync(CreateLogin()));
        _signInManager.Verify(manager => manager.CheckPasswordSignInAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_RejectsLockedAccount()
    {
        SetupLogin(RoleNames.Player, SignInResult.LockedOut);

        Assert.Null(await _service.LoginAsync(CreateLogin()));
    }

    [Fact]
    public async Task LoginAsync_ReturnsAdministratorRole()
    {
        SetupLogin(RoleNames.Admin);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        Assert.Contains(RoleNames.Admin, result.Roles);
        Assert.Null(result.ClubId);
    }

    [Fact]
    public async Task LoginAsync_ReturnsManagerClubId()
    {
        SetupLogin(RoleNames.Manager, clubId: 1);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        Assert.Contains(RoleNames.Manager, result.Roles);
        Assert.Equal(1, result.ClubId);
    }

    [Fact]
    public async Task LoginAsync_ReturnsLinkedPlayerId()
    {
        SetupLogin(RoleNames.Player, playerId: 5);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        Assert.Equal(5, result.PlayerId);
        Assert.Contains(ReadToken(result).Claims, claim => claim.Type == "PlayerId" && claim.Value == "5");
    }

    [Fact]
    public async Task LoginAsync_GeneratesCorrectJwtClaims()
    {
        var user = SetupLogin(RoleNames.Manager, clubId: 1);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        var token = ReadToken(result);
        Assert.Contains(token.Claims, claim => claim.Type == ClaimTypes.NameIdentifier && claim.Value == user.Id);
        Assert.Contains(token.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == RoleNames.Manager);
        Assert.Contains(token.Claims, claim => claim.Type == "ClubId" && claim.Value == "1");
    }

    [Fact]
    public async Task LoginAsync_GeneratesValidSignedJwt()
    {
        SetupLogin(RoleNames.Player);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = SigningKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero
        };

        var principal = new JwtSecurityTokenHandler().ValidateToken(result.Token, parameters, out _);

        Assert.True(principal.Identity?.IsAuthenticated == true);
        Assert.True(principal.IsInRole(RoleNames.Player));
    }

    [Fact]
    public async Task LoginAsync_GeneratesCorrectExpiration()
    {
        SetupLogin(RoleNames.Player);
        var beforeLogin = DateTime.UtcNow;

        var result = await _service.LoginAsync(CreateLogin());

        var afterLogin = DateTime.UtcNow;
        Assert.NotNull(result);
        Assert.InRange(result.Expiration, beforeLogin.AddMinutes(60), afterLogin.AddMinutes(60));
        Assert.InRange(ReadToken(result).ValidTo, result.Expiration.AddSeconds(-1), result.Expiration);
    }

    [Fact]
    public async Task LoginAsync_IncludesSecurityStamp()
    {
        SetupLogin(RoleNames.Player);

        var result = await _service.LoginAsync(CreateLogin());

        Assert.NotNull(result);
        Assert.Contains(ReadToken(result).Claims, claim => claim.Type == "SecurityStamp" && claim.Value == SecurityStamp);
    }

    private void SetupSuccessfulRegistration()
    {
        _userManager.Setup(manager => manager.FindByEmailAsync(Email)).ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), Password))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(manager => manager.AddToRoleAsync(It.IsAny<ApplicationUser>(), RoleNames.Player))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(manager => manager.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new[] { RoleNames.Player });
        _userManager.Setup(manager => manager.GetSecurityStampAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(SecurityStamp);
    }

    private ApplicationUser SetupLogin(
        string role, SignInResult? signInResult = null, int? clubId = null, int? playerId = null)
    {
        var user = CreateUser();
        user.ClubId = clubId;
        user.PlayerId = playerId;

        _userManager.Setup(manager => manager.FindByEmailAsync(Email)).ReturnsAsync(user);
        _signInManager.Setup(manager => manager.CheckPasswordSignInAsync(user, Password, true))
            .ReturnsAsync(signInResult ?? SignInResult.Success);
        _userManager.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(new[] { role });
        _userManager.Setup(manager => manager.GetSecurityStampAsync(user)).ReturnsAsync(SecurityStamp);

        return user;
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = "test-user-1",
        FirstName = "James",
        LastName = "Murphy",
        Email = Email,
        UserName = Email,
        SecurityStamp = SecurityStamp
    };

    private static RegisterDto CreateRegistration() => new()
    {
        FirstName = "James",
        LastName = "Murphy",
        Email = Email,
        Password = Password,
        ConfirmPassword = Password
    };

    private static LoginDto CreateLogin() => new() { Email = Email, Password = Password };

    private static JwtSecurityToken ReadToken(AuthResponseDto result)
    {
        return new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
    }
}
