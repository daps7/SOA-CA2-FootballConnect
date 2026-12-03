using FootballConnect.Data;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Repositories;

public class PlayerRepository(ApplicationDbContext context) : IPlayerRepository
{
    public async Task<IEnumerable<Player>> GetAllAsync()
    {
        return await context.Players.AsNoTracking().Include(player => player.Club).ToListAsync();
    }

    public Task<Player?> GetByIdAsync(int id)
    {
        return context.Players.Include(player => player.Club)
            .SingleOrDefaultAsync(player => player.PlayerId == id);
    }

    public async Task<IEnumerable<Player>> GetByClubIdAsync(int clubId)
    {
        return await context.Players.AsNoTracking().Include(player => player.Club)
            .Where(player => player.ClubId == clubId).ToListAsync();
    }

    public async Task<Player> AddAsync(Player player)
    {
        context.Players.Add(player);
        await context.SaveChangesAsync();
        return player;
    }

    public async Task UpdateAsync(Player player)
    {
        context.Entry(player).State = EntityState.Modified;
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Player player)
    {
        context.Players.Remove(player);
        await context.SaveChangesAsync();
    }
}
