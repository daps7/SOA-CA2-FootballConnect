using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;

namespace FootballConnect.Services;

public class GoalService : IGoalService
{
    private readonly IGoalRepository _goalRepository;
    private readonly IMatchRepository _matchRepository;
    private readonly IPlayerRepository _playerRepository;

    public GoalService(
        IGoalRepository goalRepository,
        IMatchRepository matchRepository,
        IPlayerRepository playerRepository)
    {
        _goalRepository = goalRepository;
        _matchRepository = matchRepository;
        _playerRepository = playerRepository;
    }

    public async Task<IEnumerable<GoalDto>> GetAllAsync()
    {
        var goals = await _goalRepository.GetAllAsync();
        return goals.Select(MapToDto);
    }

    public async Task<GoalDto?> GetByIdAsync(int id)
    {
        var goal = await _goalRepository.GetByIdAsync(id);
        return goal is null ? null : MapToDto(goal);
    }

    public async Task<IEnumerable<GoalDto>> GetByMatchIdAsync(int matchId)
    {
        await GetRequiredMatchAsync(matchId);

        var goals = await _goalRepository.GetByMatchIdAsync(matchId);
        return goals.Select(MapToDto);
    }

    public async Task<IEnumerable<GoalDto>> GetByPlayerIdAsync(int playerId)
    {
        await GetRequiredPlayerAsync(playerId);

        var goals = await _goalRepository.GetByPlayerIdAsync(playerId);
        return goals.Select(MapToDto);
    }

    public async Task<GoalDto> CreateAsync(CreateGoalDto dto)
    {
        var match = await GetRequiredMatchAsync(dto.MatchId);
        var player = await GetRequiredPlayerAsync(dto.PlayerId);

        if (match.Status != MatchStatus.InProgress)
        {
            throw new InvalidOperationException("Goals can only be recorded during matches in progress.");
        }

        ValidateParticipatingClub(match, player.ClubId);
        ValidateGoalTime(dto.Minute, dto.StoppageTime);

        var goal = new Goal
        {
            MatchId = dto.MatchId,
            PlayerId = dto.PlayerId,
            ClubId = player.ClubId,
            Minute = dto.Minute,
            StoppageTime = dto.StoppageTime
        };

        var createdGoal = await _goalRepository.AddAsync(goal);
        createdGoal.Player = player;
        createdGoal.Club = player.Club;

        return MapToDto(createdGoal);
    }

    public async Task<bool> UpdateAsync(int id, UpdateGoalDto dto)
    {
        var goal = await _goalRepository.GetByIdAsync(id);
        if (goal is null)
        {
            return false;
        }

        ValidateGoalTime(dto.Minute, dto.StoppageTime);

        if (goal.PlayerId != dto.PlayerId)
        {
            var player = await GetRequiredPlayerAsync(dto.PlayerId);
            var match = await GetRequiredMatchAsync(goal.MatchId);
            ValidateParticipatingClub(match, player.ClubId);

            if (player.ClubId != goal.ClubId)
            {
                throw new ArgumentException("The replacement goalscorer must belong to the original scoring club.");
            }

            goal.PlayerId = dto.PlayerId;
            goal.Player = player;
        }

        goal.Minute = dto.Minute;
        goal.StoppageTime = dto.StoppageTime;

        await _goalRepository.UpdateAsync(goal);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var goal = await _goalRepository.GetByIdAsync(id);
        if (goal is null)
        {
            return false;
        }

        await _goalRepository.DeleteAsync(goal);
        return true;
    }

    private async Task<Match> GetRequiredMatchAsync(int matchId)
    {
        return await _matchRepository.GetByIdAsync(matchId)
            ?? throw new KeyNotFoundException("Match does not exist.");
    }

    private async Task<Player> GetRequiredPlayerAsync(int playerId)
    {
        return await _playerRepository.GetByIdAsync(playerId)
            ?? throw new KeyNotFoundException("Player does not exist.");
    }

    private static void ValidateParticipatingClub(Match match, int clubId)
    {
        if (clubId != match.HomeClubId && clubId != match.AwayClubId)
        {
            throw new ArgumentException("The player must belong to a club participating in the match.");
        }
    }

    private static void ValidateGoalTime(int minute, int stoppageTime)
    {
        if (minute < 1 || minute > 90)
        {
            throw new ArgumentException("Goal minute must be between 1 and 90.");
        }

        if (stoppageTime < 0)
        {
            throw new ArgumentException("Stoppage time cannot be negative.");
        }

        if (stoppageTime > 0 && minute != 45 && minute != 90)
        {
            throw new ArgumentException("Stoppage time can only be recorded at minute 45 or 90.");
        }
    }

    private static GoalDto MapToDto(Goal goal)
    {
        return new GoalDto
        {
            GoalId = goal.GoalId,
            MatchId = goal.MatchId,
            PlayerId = goal.PlayerId,
            PlayerName = goal.Player is null ? string.Empty : $"{goal.Player.FirstName} {goal.Player.LastName}",
            ClubId = goal.ClubId,
            ClubName = goal.Club?.Name ?? string.Empty,
            Minute = goal.Minute,
            StoppageTime = goal.StoppageTime
        };
    }
}
