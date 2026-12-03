using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;

namespace FootballConnect.Services;

public class StatisticsService(IStatisticsRepository statisticsRepository) : IStatisticsService
{
    public async Task<IEnumerable<PlayerStatisticsDto>> GetAllPlayerStatisticsAsync()
    {
        var players = await statisticsRepository.GetPlayersWithGoalsAsync();

        return players
            .Select(CalculatePlayerStatistics)
            .OrderByDescending(player => player.TotalGoals)
            .ThenBy(player => player.PlayerName)
            .ThenBy(player => player.PlayerId)
            .ToList();
    }

    public async Task<PlayerStatisticsDto?> GetPlayerStatisticsAsync(int playerId)
    {
        var player = await statisticsRepository.GetPlayerWithGoalsAsync(playerId);
        return player is null ? null : CalculatePlayerStatistics(player);
    }

    public async Task<IEnumerable<PlayerStatisticsDto>> GetTopScorersAsync(int limit)
    {
        if (limit is < 1 or > 100)
        {
            throw new ArgumentException("Limit must be between 1 and 100.");
        }

        var statistics = await GetAllPlayerStatisticsAsync();

        return statistics
            .Where(player => player.TotalGoals > 0)
            .Take(limit)
            .ToList();
    }

    private static PlayerStatisticsDto CalculatePlayerStatistics(Player player)
    {
        var goals = player.Goals
            .Where(goal => goal.Match.Status == MatchStatus.Completed)
            .ToList();

        return new PlayerStatisticsDto
        {
            PlayerId = player.PlayerId,
            PlayerName = $"{player.FirstName} {player.LastName}",
            ClubId = player.ClubId,
            ClubName = player.Club?.Name ?? string.Empty,
            Position = player.Position,
            TotalGoals = goals.Count,
            MatchesScoredIn = goals.Select(goal => goal.MatchId).Distinct().Count(),
            FirstHalfGoals = goals.Count(goal => goal.Minute <= 45),
            SecondHalfGoals = goals.Count(goal => goal.Minute > 45),
            StoppageTimeGoals = goals.Count(goal => goal.StoppageTime > 0),
            GoalsByClub = goals
                .GroupBy(goal => goal.ClubId)
                .Select(group => new PlayerClubStatisticsDto
                {
                    ClubId = group.Key,
                    ClubName = group.First().Club?.Name ?? string.Empty,
                    TotalGoals = group.Count()
                })
                .OrderByDescending(club => club.TotalGoals)
                .ThenBy(club => club.ClubId)
                .ToList()
        };
    }
}
