using FootballConnect.Data;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Repositories;

public class ClubRepository : IClubRepository
{
    private readonly ApplicationDbContext _context;

    public ClubRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Club>> GetAllAsync()
    {
        return await _context.Clubs
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Club?> GetByIdAsync(int id)
    {
        return await _context.Clubs.FindAsync(id);
    }

    public async Task<Club> AddAsync(Club club)
    {
        await _context.Clubs.AddAsync(club);

        await _context.SaveChangesAsync();

        return club;
    }

    public async Task UpdateAsync(Club club)
    {
        _context.Clubs.Update(club);

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Club club)
    {
        _context.Clubs.Remove(club);

        await _context.SaveChangesAsync();
    }
}
