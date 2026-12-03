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
