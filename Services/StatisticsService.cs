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

    public async Task<IEnumerable<ClubStatisticsDto>> GetAllClubStatisticsAsync()
    {
        var clubs = await statisticsRepository.GetAllClubsAsync();
        var matches = (await statisticsRepository.GetCompletedMatchesAsync()).ToList();

        return clubs.Select(club => CalculateClubStatistics(club, matches))
            .OrderBy(club => club.ClubName)
            .ThenBy(club => club.ClubId)
            .ToList();
    }

    public async Task<ClubStatisticsDto?> GetClubStatisticsAsync(int clubId)
    {
        var club = await statisticsRepository.GetClubByIdAsync(clubId);
        if (club is null)
        {
            return null;
        }

        var matches = await statisticsRepository.GetCompletedMatchesAsync();
        return CalculateClubStatistics(club, matches);
    }

    public async Task<IEnumerable<LeagueTableEntryDto>> GetLeagueTableAsync()
    {
        var statistics = await GetAllClubStatisticsAsync();

        return statistics
            .OrderByDescending(club => club.Points)
            .ThenByDescending(club => club.GoalDifference)
            .ThenByDescending(club => club.GoalsFor)
            .ThenBy(club => club.ClubName)
            .ThenBy(club => club.ClubId)
            .Select((club, index) => new LeagueTableEntryDto
            {
                Position = index + 1,
                ClubId = club.ClubId,
                ClubName = club.ClubName,
                Location = club.Location,
                MatchesPlayed = club.MatchesPlayed,
                Wins = club.Wins,
                Draws = club.Draws,
                Losses = club.Losses,
                GoalsFor = club.GoalsFor,
                GoalsAgainst = club.GoalsAgainst,
                GoalDifference = club.GoalDifference,
                Points = club.Points,
                WinPercentage = club.WinPercentage,
                CleanSheets = club.CleanSheets,
                HomeWins = club.HomeWins,
                AwayWins = club.AwayWins
            })
            .ToList();
    }

    private static ClubStatisticsDto CalculateClubStatistics(Club club, IEnumerable<Match> matches)
    {
        var statistics = new ClubStatisticsDto
        {
            ClubId = club.ClubId,
            ClubName = club.Name,
            Location = club.Location
        };

        var clubMatches = matches.Where(match => match.Status == MatchStatus.Completed &&
            (match.HomeClubId == club.ClubId || match.AwayClubId == club.ClubId));

        foreach (var match in clubMatches)
        {
            var isHome = match.HomeClubId == club.ClubId;
            var opponentId = isHome ? match.AwayClubId : match.HomeClubId;
            var goalsFor = match.Goals.Count(goal => goal.ClubId == club.ClubId);
            var goalsAgainst = match.Goals.Count(goal => goal.ClubId == opponentId);

            statistics.MatchesPlayed++;
            statistics.GoalsFor += goalsFor;
            statistics.GoalsAgainst += goalsAgainst;

            if (goalsFor > goalsAgainst)
            {
                statistics.Wins++;
                if (isHome)
                {
                    statistics.HomeWins++;
                }
                else
                {
                    statistics.AwayWins++;
                }
            }
            else if (goalsFor == goalsAgainst)
            {
                statistics.Draws++;
            }
            else
            {
                statistics.Losses++;
            }

            if (goalsAgainst == 0)
            {
                statistics.CleanSheets++;
            }
        }

        statistics.GoalDifference = statistics.GoalsFor - statistics.GoalsAgainst;
        statistics.Points = statistics.Wins * 3 + statistics.Draws;
        statistics.WinPercentage = statistics.MatchesPlayed == 0
            ? 0
            : Math.Round((double)statistics.Wins / statistics.MatchesPlayed * 100, 2);

        return statistics;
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
