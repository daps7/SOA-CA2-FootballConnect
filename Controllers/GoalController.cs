using FootballConnect.Constants;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/goals")]
[Authorize]
public class GoalController : ControllerBase
{
    private readonly IGoalService _goalService;
    private readonly IClubAccessService _clubAccessService;

    public GoalController(IGoalService goalService, IClubAccessService clubAccessService)
    {
        _goalService = goalService;
        _clubAccessService = clubAccessService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var goals = await _goalService.GetAllAsync();
        return Ok(goals);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var goal = await _goalService.GetByIdAsync(id);
        return goal is null ? NotFound() : Ok(goal);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Create(CreateGoalDto dto)
    {
        if (!User.IsInRole(RoleNames.Admin) && !await _clubAccessService.CanManageMatchAsync(User, dto.MatchId))
        {
            return Forbid();
        }

        try
        {
            var goal = await _goalService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = goal.GoalId }, goal);
        }
        catch (KeyNotFoundException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Update(int id, UpdateGoalDto dto)
    {
        var goal = await _goalService.GetByIdAsync(id);
        if (goal is null)
        {
            return NotFound();
        }

        if (!await _clubAccessService.CanManageGoalAsync(User, id))
        {
            return Forbid();
        }


        try
        {
            var updated = await _goalService.UpdateAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }
        catch (KeyNotFoundException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var goal = await _goalService.GetByIdAsync(id);
        if (goal is null)
        {
            return NotFound();
        }

        if (!await _clubAccessService.CanManageGoalAsync(User, id))
        {
            return Forbid();
        }


        var deleted = await _goalService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("/api/matches/{matchId}/goals")]
    public async Task<IActionResult> GetByMatchId(int matchId)
    {
        try
        {
            var goals = await _goalService.GetByMatchIdAsync(matchId);
            return Ok(goals);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpGet("/api/players/{playerId}/goals")]
    public async Task<IActionResult> GetByPlayerId(int playerId)
    {
        try
        {
            var goals = await _goalService.GetByPlayerIdAsync(playerId);
            return Ok(goals);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
