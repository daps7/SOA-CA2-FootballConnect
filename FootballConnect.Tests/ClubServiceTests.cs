using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;

namespace FootballConnect.Tests;

public class ClubServiceTests
{
    private readonly Mock<IClubRepository> _mockRepository;
    private readonly ClubService _clubService;

    public ClubServiceTests()
    {
        _mockRepository = new Mock<IClubRepository>();
        _clubService = new ClubService(_mockRepository.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllClubs()
    {
        // Arrange
        var clubs = new List<Club>
        {
            new Club
            {
                ClubId = 1,
                Name = "Dundalk FC",
                Location = "Dundalk"
            },
            new Club
            {
                ClubId = 2,
                Name = "Drogheda United",
                Location = "Drogheda"
            }
        };

        _mockRepository
            .Setup(repo => repo.GetAllAsync())
            .ReturnsAsync(clubs);

        // Act
        var result = await _clubService.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count());
        Assert.Equal("Dundalk FC", result.First().Name);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectClub()
    {
        // Arrange
        var club = new Club
        {
            ClubId = 1,
            Name = "Dundalk FC",
            Location = "Dundalk"
        };

        _mockRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(club);

        // Act
        var result = await _clubService.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.ClubId);
        Assert.Equal("Dundalk FC", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenClubDoesNotExist()
    {
        // Arrange
        _mockRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Club?)null);

        // Act
        var result = await _clubService.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_CreatesClub()
    {
        // Arrange
        var dto = new CreateClubDto
        {
            Name = "Dundalk FC",
            Location = "Dundalk"
        };

        _mockRepository
            .Setup(repo => repo.AddAsync(It.IsAny<Club>()))
            .ReturnsAsync((Club club) =>
            {
                club.ClubId = 1;
                return club;
            });

        // Act
        var result = await _clubService.CreateAsync(dto);

        // Assert
        Assert.Equal(1, result.ClubId);
        Assert.Equal("Dundalk FC", result.Name);

        _mockRepository.Verify(
            repo => repo.AddAsync(It.IsAny<Club>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingClub()
    {
        // Arrange
        var club = new Club
        {
            ClubId = 1,
            Name = "Dundalk FC",
            Location = "Dundalk"
        };

        var dto = new UpdateClubDto
        {
            Name = "Dundalk FC",
            Location = "Oriel Park"
        };

        _mockRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(club);

        // Act
        var result = await _clubService.UpdateAsync(1, dto);

        // Assert
        Assert.True(result);
        Assert.Equal("Oriel Park", club.Location);

        _mockRepository.Verify(
            repo => repo.UpdateAsync(club),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseWhenClubDoesNotExist()
    {
        // Arrange
        var dto = new UpdateClubDto
        {
            Name = "Dundalk FC",
            Location = "Dundalk"
        };

        _mockRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Club?)null);

        // Act
        var result = await _clubService.UpdateAsync(999, dto);

        // Assert
        Assert.False(result);

        _mockRepository.Verify(
            repo => repo.UpdateAsync(It.IsAny<Club>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingClub()
    {
        // Arrange
        var club = new Club
        {
            ClubId = 1,
            Name = "Dundalk FC",
            Location = "Dundalk"
        };

        _mockRepository
            .Setup(repo => repo.GetByIdAsync(1))
            .ReturnsAsync(club);

        // Act
        var result = await _clubService.DeleteAsync(1);

        // Assert
        Assert.True(result);

        _mockRepository.Verify(
            repo => repo.DeleteAsync(club),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseWhenClubDoesNotExist()
    {
        // Arrange
        _mockRepository
            .Setup(repo => repo.GetByIdAsync(999))
            .ReturnsAsync((Club?)null);

        // Act
        var result = await _clubService.DeleteAsync(999);

        // Assert
        Assert.False(result);

        _mockRepository.Verify(
            repo => repo.DeleteAsync(It.IsAny<Club>()),
            Times.Never);
    }
}