using FootballConnect.Data;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Repositories;

public class GoalRepository : IGoalRepository
{
    private readonly ApplicationDbContext _context;

    public GoalRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Goal>> GetAllAsync()
    {
        return await GoalsWithDetails()
            .AsNoTracking()
            .ToListAsync();
    }

    public Task<Goal?> GetByIdAsync(int id)
    {
        return GoalsWithDetails()
            .Include(goal => goal.Match)
            .FirstOrDefaultAsync(goal => goal.GoalId == id);
    }

    public async Task<IEnumerable<Goal>> GetByMatchIdAsync(int matchId)
    {
        return await GoalsWithDetails()
            .Where(goal => goal.MatchId == matchId)
            .OrderBy(goal => goal.Minute)
            .ThenBy(goal => goal.StoppageTime)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Goal>> GetByPlayerIdAsync(int playerId)
    {
        return await GoalsWithDetails()
            .Where(goal => goal.PlayerId == playerId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Goal> AddAsync(Goal goal)
    {
        await _context.Goals.AddAsync(goal);
        await _context.SaveChangesAsync();

        return goal;
    }

    public Task UpdateAsync(Goal goal)
    {
        // GetByIdAsync loads the goal as a tracked entity.
        return _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Goal goal)
    {
        _context.Goals.Remove(goal);
        await _context.SaveChangesAsync();
    }

    private IQueryable<Goal> GoalsWithDetails()
    {
        return _context.Goals
            .Include(goal => goal.Player)
            .Include(goal => goal.Club);
    }
}
