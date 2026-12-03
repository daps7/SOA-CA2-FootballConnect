using FootballConnect.Data;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Repositories;

public class MatchRepository : IMatchRepository
{
    private readonly ApplicationDbContext _context;

    public MatchRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Match>> GetAllAsync()
    {
        return await MatchesWithDetails()
            .AsNoTracking()
            .ToListAsync();
    }

    public Task<Match?> GetByIdAsync(int id)
    {
        return MatchesWithDetails()
            .FirstOrDefaultAsync(match => match.MatchId == id);
    }

    public async Task<IEnumerable<Match>> GetByClubIdAsync(int clubId)
    {
        return await MatchesWithDetails()
            .Where(match => match.HomeClubId == clubId || match.AwayClubId == clubId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Match> AddAsync(Match match)
    {
        await _context.Matches.AddAsync(match);
        await _context.SaveChangesAsync();

        return match;
    }

    public async Task UpdateAsync(Match match)
    {
        // GetByIdAsync loads the match as a tracked entity.
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Match match)
    {
        _context.Matches.Remove(match);
        await _context.SaveChangesAsync();
    }

    private IQueryable<Match> MatchesWithDetails()
    {
        return _context.Matches
            .Include(match => match.HomeClub)
            .Include(match => match.AwayClub)
            .Include(match => match.Goals);
    }
}
