using FootballConnect.Data;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Repositories;

public class PlayerRepository : IPlayerRepository
{
    private readonly ApplicationDbContext _context;

    public PlayerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Player>> GetAllAsync()
    {
        return await _context.Players.AsNoTracking().Include(player => player.Club).ToListAsync();
    }

    public Task<Player?> GetByIdAsync(int id)
    {
        return _context.Players.Include(player => player.Club)
            .FirstOrDefaultAsync(player => player.PlayerId == id);
    }

    public async Task<IEnumerable<Player>> GetByClubIdAsync(int clubId)
    {
        return await _context.Players.AsNoTracking().Include(player => player.Club)
            .Where(player => player.ClubId == clubId).ToListAsync();
    }

    public async Task<Player> AddAsync(Player player)
    {
        await _context.Players.AddAsync(player);
        await _context.SaveChangesAsync();
        return player;
    }

    public async Task UpdateAsync(Player player)
    {
        _context.Players.Update(player);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Player player)
    {
        _context.Players.Remove(player);
        await _context.SaveChangesAsync();
    }
}
