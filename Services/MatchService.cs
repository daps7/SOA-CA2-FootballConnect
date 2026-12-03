using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;

namespace FootballConnect.Services;

public class MatchService : IMatchService
{
    private readonly IMatchRepository _matchRepository;
    private readonly IClubRepository _clubRepository;

    public MatchService(IMatchRepository matchRepository, IClubRepository clubRepository)
    {
        _matchRepository = matchRepository;
        _clubRepository = clubRepository;
    }

    public async Task<IEnumerable<MatchDto>> GetAllAsync()
    {
        var matches = await _matchRepository.GetAllAsync();
        return matches.Select(MapToDto);
    }

    public async Task<MatchDto?> GetByIdAsync(int id)
    {
        var match = await _matchRepository.GetByIdAsync(id);
        return match is null ? null : MapToDto(match);
    }

    public async Task<IEnumerable<MatchDto>> GetByClubIdAsync(int clubId)
    {
        if (await _clubRepository.GetByIdAsync(clubId) is null)
        {
            throw new KeyNotFoundException("Club does not exist.");
        }

        var matches = await _matchRepository.GetByClubIdAsync(clubId);
        return matches.Select(MapToDto);
    }

    public async Task<MatchDto> CreateAsync(CreateMatchDto dto)
    {
        var (homeClub, awayClub) = await GetParticipatingClubsAsync(dto.HomeClubId, dto.AwayClubId);
        var matchDate = dto.MatchDate ?? throw new ArgumentException("Match date is required.");

        var match = new Match
        {
            HomeClubId = dto.HomeClubId,
            AwayClubId = dto.AwayClubId,
            MatchDate = matchDate,
            Venue = dto.Venue.Trim(),
            Status = MatchStatus.Scheduled
        };

        var createdMatch = await _matchRepository.AddAsync(match);
        createdMatch.HomeClub = homeClub;
        createdMatch.AwayClub = awayClub;

        return MapToDto(createdMatch);
    }

    public async Task<bool> UpdateAsync(int id, UpdateMatchDto dto)
    {
        var match = await _matchRepository.GetByIdAsync(id);
        if (match is null)
        {
            return false;
        }

        var (homeClub, awayClub) = await GetParticipatingClubsAsync(dto.HomeClubId, dto.AwayClubId);
        var matchDate = dto.MatchDate ?? throw new ArgumentException("Match date is required.");

        if (!Enum.IsDefined(dto.Status))
        {
            throw new ArgumentException("Invalid match status.");
        }

        ValidateStatusTransition(match.Status, dto.Status);

        var clubsChanged = match.HomeClubId != dto.HomeClubId || match.AwayClubId != dto.AwayClubId;
        if (clubsChanged && (match.Goals.Any() || match.Status != MatchStatus.Scheduled))
        {
            throw new InvalidOperationException("Cannot change clubs after a match has started or goals have been recorded.");
        }

        match.HomeClubId = dto.HomeClubId;
        match.AwayClubId = dto.AwayClubId;
        match.HomeClub = homeClub;
        match.AwayClub = awayClub;
        match.MatchDate = matchDate;
        match.Venue = dto.Venue.Trim();
        match.Status = dto.Status;

        await _matchRepository.UpdateAsync(match);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var match = await _matchRepository.GetByIdAsync(id);
        if (match is null)
        {
            return false;
        }

        await _matchRepository.DeleteAsync(match);
        return true;
    }

    private static void ValidateStatusTransition(MatchStatus currentStatus, MatchStatus newStatus)
    {
        if (currentStatus == newStatus)
        {
            return;
        }

        var allowed = currentStatus switch
        {
            MatchStatus.Scheduled => newStatus is MatchStatus.InProgress or MatchStatus.Cancelled,
            MatchStatus.InProgress => newStatus is MatchStatus.Completed or MatchStatus.Cancelled,
            _ => false
        };

        if (!allowed)
        {
            throw new InvalidOperationException($"Cannot change match status from {currentStatus} to {newStatus}.");
        }
    }

    private async Task<(Club HomeClub, Club AwayClub)> GetParticipatingClubsAsync(int homeClubId, int awayClubId)
    {
        if (homeClubId == awayClubId)
        {
            throw new ArgumentException("A club cannot play against itself.");
        }

        var homeClub = await _clubRepository.GetByIdAsync(homeClubId);
        var awayClub = await _clubRepository.GetByIdAsync(awayClubId);

        if (homeClub is null || awayClub is null)
        {
            throw new KeyNotFoundException("One or both clubs do not exist.");
        }

        return (homeClub, awayClub);
    }

    private static MatchDto MapToDto(Match match)
    {
        return new MatchDto
        {
            MatchId = match.MatchId,
            HomeClubId = match.HomeClubId,
            HomeClubName = match.HomeClub?.Name ?? string.Empty,
            AwayClubId = match.AwayClubId,
            AwayClubName = match.AwayClub?.Name ?? string.Empty,
            MatchDate = match.MatchDate,
            Venue = match.Venue,
            Status = match.Status,
            HomeScore = match.Goals.Count(goal => goal.ClubId == match.HomeClubId),
            AwayScore = match.Goals.Count(goal => goal.ClubId == match.AwayClubId)
        };
    }
}
