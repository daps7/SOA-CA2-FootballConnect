using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using FootballConnect.Services;
using Moq;
using Xunit;

namespace FootballConnect.Tests;

public class ClubServiceTests
{
    private readonly Mock<IClubRepository> _repository = new(MockBehavior.Strict);
    private readonly ClubService _service;

    public ClubServiceTests()
    {
        _service = new ClubService(_repository.Object);
    }

    [Fact]
    public async Task GetAllAsync_MapsEachClubToADto()
    {
        var dundalk = new Club { ClubId = 1, Name = "Dundalk FC", Location = "Dundalk" };
        var drogheda = new Club { ClubId = 2, Name = "Drogheda United", Location = "Drogheda" };
        _repository.Setup(repo => repo.GetAllAsync()).ReturnsAsync(new[] { dundalk, drogheda });

        var result = await _service.GetAllAsync();

        Assert.Collection(result,
            dto => AssertClubMatches(dundalk, dto),
            dto => AssertClubMatches(drogheda, dto));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAnEmptyCollectionWhenThereAreNoClubs()
    {
        _repository.Setup(repo => repo.GetAllAsync()).ReturnsAsync(Array.Empty<Club>());

        Assert.Empty(await _service.GetAllAsync());
    }

    [Fact]
    public async Task GetByIdAsync_MapsTheRequestedClubToADto()
    {
        var club = new Club { ClubId = 7, Name = "Dundalk FC", Location = "Dundalk" };
        _repository.Setup(repo => repo.GetByIdAsync(7)).ReturnsAsync(club);

        var result = await _service.GetByIdAsync(7);

        Assert.NotNull(result);
        AssertClubMatches(club, result);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenTheClubIsMissing()
    {
        _repository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Club?)null);

        Assert.Null(await _service.GetByIdAsync(999));
    }

    [Fact]
    public async Task CreateAsync_SavesTrimmedValuesAndReturnsThePersistedClub()
    {
        var input = new CreateClubDto { Name = "  Dundalk FC ", Location = " Dundalk  " };
        var savedClub = new Club { ClubId = 7, Name = "Dundalk FC", Location = "Dundalk" };
        _repository
            .Setup(repo => repo.AddAsync(It.Is<Club>(club =>
                club.Name == "Dundalk FC" && club.Location == "Dundalk")))
            .ReturnsAsync(savedClub);

        var result = await _service.CreateAsync(input);

        AssertClubMatches(savedClub, result);
        _repository.Verify(repo => repo.AddAsync(It.IsAny<Club>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_SavesBothTrimmedFieldsOnTheExistingClub()
    {
        var club = new Club { ClubId = 7, Name = "Dundalk", Location = "Dundalk" };
        var input = new UpdateClubDto { Name = "  Dundalk FC ", Location = " Oriel Park  " };
        _repository.Setup(repo => repo.GetByIdAsync(7)).ReturnsAsync(club);
        _repository
            .Setup(repo => repo.UpdateAsync(It.Is<Club>(updated =>
                ReferenceEquals(updated, club) && updated.ClubId == 7 &&
                updated.Name == "Dundalk FC" && updated.Location == "Oriel Park")))
            .Returns(Task.CompletedTask);

        Assert.True(await _service.UpdateAsync(7, input));

        _repository.Verify(repo => repo.UpdateAsync(It.IsAny<Club>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseAndDoesNotSaveWhenTheClubIsMissing()
    {
        var input = new UpdateClubDto { Name = "Dundalk FC", Location = "Dundalk" };
        _repository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Club?)null);

        Assert.False(await _service.UpdateAsync(999, input));

        _repository.Verify(repo => repo.UpdateAsync(It.IsAny<Club>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DeletesTheRequestedClub()
    {
        var club = new Club { ClubId = 7, Name = "Dundalk FC", Location = "Dundalk" };
        _repository.Setup(repo => repo.GetByIdAsync(7)).ReturnsAsync(club);
        _repository.Setup(repo => repo.DeleteAsync(club)).Returns(Task.CompletedTask);

        Assert.True(await _service.DeleteAsync(7));

        _repository.Verify(repo => repo.DeleteAsync(club), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseAndDoesNotDeleteWhenTheClubIsMissing()
    {
        _repository.Setup(repo => repo.GetByIdAsync(999)).ReturnsAsync((Club?)null);

        Assert.False(await _service.DeleteAsync(999));

        _repository.Verify(repo => repo.DeleteAsync(It.IsAny<Club>()), Times.Never);
    }

    private static void AssertClubMatches(Club club, ClubDto dto)
    {
        Assert.Equal(club.ClubId, dto.ClubId);
        Assert.Equal(club.Name, dto.Name);
        Assert.Equal(club.Location, dto.Location);
    }
}
