using FootballConnect.Data;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Repositories;

public class StatisticsRepository(ApplicationDbContext context) : IStatisticsRepository
{
    public async Task<IEnumerable<Player>> GetPlayersWithGoalsAsync()
    {
        return await PlayersWithGoals().ToListAsync();
    }

    public Task<Player?> GetPlayerWithGoalsAsync(int playerId)
    {
        return PlayersWithGoals().FirstOrDefaultAsync(player => player.PlayerId == playerId);
    }

    public async Task<IEnumerable<Club>> GetAllClubsAsync()
    {
        return await context.Clubs.AsNoTracking().ToListAsync();
    }

    public Task<Club?> GetClubByIdAsync(int clubId)
    {
        return context.Clubs.AsNoTracking().FirstOrDefaultAsync(club => club.ClubId == clubId);
    }

    public async Task<IEnumerable<Match>> GetCompletedMatchesAsync()
    {
        return await context.Matches
            .Where(match => match.Status == MatchStatus.Completed)
            .Include(match => match.Goals)
            .AsNoTracking()
            .ToListAsync();
    }

    private IQueryable<Player> PlayersWithGoals()
    {
        return context.Players
            .AsNoTracking()
            .Include(player => player.Club)
            .Include(player => player.Goals)
                .ThenInclude(goal => goal.Match)
            .Include(player => player.Goals)
                .ThenInclude(goal => goal.Club);
    }
}
