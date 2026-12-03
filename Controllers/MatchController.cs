using FootballConnect.Constants;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/matches")]
[Authorize]
public class MatchController : ControllerBase
{
    private readonly IMatchService _matchService;
    private readonly IClubAccessService _clubAccessService;

    public MatchController(IMatchService matchService, IClubAccessService clubAccessService)
    {
        _matchService = matchService;
        _clubAccessService = clubAccessService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _matchService.GetAllAsync());
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var match = await _matchService.GetByIdAsync(id);
        return match is null ? NotFound() : Ok(match);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Create(CreateMatchDto dto)
    {
        if (!await _clubAccessService.CanManageClubAsync(User, dto.HomeClubId) &&
            !await _clubAccessService.CanManageClubAsync(User, dto.AwayClubId))
        {
            return Forbid();
        }

        try
        {
            var match = await _matchService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = match.MatchId }, match);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Update(int id, UpdateMatchDto dto)
    {
        var match = await _matchService.GetByIdAsync(id);
        if (match is null)
        {
            return NotFound();
        }

        if (!await _clubAccessService.CanManageMatchAsync(User, id))
        {
            return Forbid();
        }

        if (!User.IsInRole(RoleNames.Admin) &&
            (match.HomeClubId != dto.HomeClubId || match.AwayClubId != dto.AwayClubId))
        {
            return Forbid();
        }


        try
        {
            var updated = await _matchService.UpdateAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var match = await _matchService.GetByIdAsync(id);
        if (match is null)
        {
            return NotFound();
        }

        if (!await _clubAccessService.CanManageMatchAsync(User, id))
        {
            return Forbid();
        }

        if (!User.IsInRole(RoleNames.Admin))
        {
            if (match.Status != MatchStatus.Scheduled)
            {
                return Conflict("Managers can only delete scheduled matches.");
            }

            if (match.HomeScore > 0 || match.AwayScore > 0)
            {
                return Conflict("Cannot delete a match with recorded goals.");
            }
        }

        var deleted = await _matchService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("/api/clubs/{clubId}/matches")]
    public async Task<IActionResult> GetByClubId(int clubId)
    {
        try
        {
            return Ok(await _matchService.GetByClubIdAsync(clubId));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
