using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;

namespace FootballConnect.Tests;

public class PlayerServiceTests
{
    private readonly Mock<IPlayerRepository> _mockPlayerRepository;
    private readonly Mock<IClubRepository> _mockClubRepository;
    private readonly PlayerService _playerService;

    public PlayerServiceTests()
    {
        _mockPlayerRepository = new Mock<IPlayerRepository>();
        _mockClubRepository = new Mock<IClubRepository>();

        _playerService = new PlayerService(
            _mockPlayerRepository.Object,
            _mockClubRepository.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllPlayers()
    {
        // Arrange
        var players = new List<Player>
        {
            new Player
            {
                PlayerId = 1,
                FirstName = "James",
                LastName = "Murphy",
                Position = "Striker",
                ClubId = 1
            },
            new Player
            {
                PlayerId = 2,
                FirstName = "Jack",
                LastName = "Kelly",
                Position = "Defender",
                ClubId = 1
            }
        };

        _mockPlayerRepository
            .Setup(repo => repo.GetAllAsync())
            .ReturnsAsync(players);

        // Act
        var result = await _playerService.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count());
        Assert.Equal("James", result.First().FirstName);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectPlayer()
    {
        // Arrange
        var player = new Player
        {
            PlayerId = 1,
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1
        };

        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(player);

        // Act
        var result = await _playerService.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.PlayerId);
        Assert.Equal("James", result.FirstName);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenPlayerDoesNotExist()
    {
        // Arrange
        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Player?)null);

        // Act
        var result = await _playerService.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_CreatesPlayerWithValidClub()
    {
        // Arrange
        var club = new Club
        {
            ClubId = 1,
            Name = "Dundalk FC",
            Location = "Dundalk"
        };

        var dto = new CreatePlayerDto
        {
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1
        };

        _mockClubRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(club);

        _mockPlayerRepository
            .Setup(repo => repo.AddAsync(It.IsAny<Player>()))
            .ReturnsAsync((Player player) =>
            {
                player.PlayerId = 1;
                return player;
            });

        // Act
        var result = await _playerService.CreateAsync(dto);

        // Assert
        Assert.Equal(1, result.PlayerId);
        Assert.Equal("James", result.FirstName);
        Assert.Equal("Dundalk FC", result.ClubName);
        Assert.Equal(1, result.ClubId);

        _mockPlayerRepository.Verify(
            repo => repo.AddAsync(It.IsAny<Player>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ThrowsExceptionWhenClubDoesNotExist()
    {
        // Arrange
        var dto = new CreatePlayerDto
        {
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 999
        };

        _mockClubRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Club?)null);

        // Act and Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _playerService.CreateAsync(dto));

        _mockPlayerRepository.Verify(
            repo => repo.AddAsync(It.IsAny<Player>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingPlayer()
    {
        // Arrange
        var club = new Club
        {
            ClubId = 1,
            Name = "Dundalk FC"
        };

        var player = new Player
        {
            PlayerId = 1,
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1
        };

        var dto = new UpdatePlayerDto
        {
            FirstName = "James",
            LastName = "Murphy",
            Position = "Midfielder",
            ClubId = 1
        };

        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(player);

        _mockClubRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(club);

        // Act
        var result = await _playerService.UpdateAsync(1, dto);

        // Assert
        Assert.True(result);
        Assert.Equal("Midfielder", player.Position);

        _mockPlayerRepository.Verify(
            repo => repo.UpdateAsync(player),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseWhenPlayerDoesNotExist()
    {
        // Arrange
        var dto = new UpdatePlayerDto
        {
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1
        };

        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Player?)null);

        // Act
        var result = await _playerService.UpdateAsync(999, dto);

        // Assert
        Assert.False(result);

        _mockPlayerRepository.Verify(
            repo => repo.UpdateAsync(It.IsAny<Player>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsExceptionWhenClubDoesNotExist()
    {
        // Arrange
        var player = new Player
        {
            PlayerId = 1,
            FirstName = "James",
            LastName = "Murphy",
            Position = "Striker",
            ClubId = 1
        };

        var dto = new UpdatePlayerDto
        {
            FirstName = "James",
            LastName = "Murphy",
            Position = "Midfielder",
            ClubId = 999
        };

        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(player);

        _mockClubRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Club?)null);

        // Act and Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _playerService.UpdateAsync(1, dto));

        Assert.Equal(1, player.ClubId);

        _mockPlayerRepository.Verify(
            repo => repo.UpdateAsync(It.IsAny<Player>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingPlayer()
    {
        // Arrange
        var player = new Player
        {
            PlayerId = 1,
            FirstName = "James",
            LastName = "Murphy",
            ClubId = 1
        };

        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(player);

        // Act
        var result = await _playerService.DeleteAsync(1);

        // Assert
        Assert.True(result);

        _mockPlayerRepository.Verify(
            repo => repo.DeleteAsync(player),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseWhenPlayerDoesNotExist()
    {
        // Arrange
        _mockPlayerRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Player?)null);

        // Act
        var result = await _playerService.DeleteAsync(999);

        // Assert
        Assert.False(result);

        _mockPlayerRepository.Verify(
            repo => repo.DeleteAsync(It.IsAny<Player>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByClubIdAsync_ReturnsPlayersFromClub()
    {
        // Arrange
        var club = new Club
        {
            ClubId = 1,
            Name = "Dundalk FC"
        };

        var players = new List<Player>
        {
            new Player
            {
                PlayerId = 1,
                FirstName = "James",
                ClubId = 1,
                Club = club
            },
            new Player
            {
                PlayerId = 2,
                FirstName = "Jack",
                ClubId = 1,
                Club = club
            }
        };

        _mockClubRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(club);

        _mockPlayerRepository
            .Setup(repo => repo.GetByClubIdAsync(1))
            .ReturnsAsync(players);

        // Act
        var result = await _playerService.GetByClubIdAsync(1);

        // Assert
        Assert.Equal(2, result.Count());

        Assert.All(result, player =>
            Assert.Equal(1, player.ClubId));

        _mockPlayerRepository.Verify(
            repo => repo.GetByClubIdAsync(1),
            Times.Once);
    }

    [Fact]
    public async Task GetByClubIdAsync_ThrowsExceptionWhenClubDoesNotExist()
    {
        // Arrange
        _mockClubRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Club?)null);

        // Act and Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _playerService.GetByClubIdAsync(999));

        _mockPlayerRepository.Verify(
            repo => repo.GetByClubIdAsync(It.IsAny<int>()),
            Times.Never);
    }
}