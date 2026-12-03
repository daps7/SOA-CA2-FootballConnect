using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/matches")]
public class MatchController : ControllerBase
{
    private readonly IMatchService _matchService;

    public MatchController(IMatchService matchService)
    {
        _matchService = matchService;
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
    public async Task<IActionResult> Create(CreateMatchDto dto)
    {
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
    public async Task<IActionResult> Update(int id, UpdateMatchDto dto)
    {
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
    public async Task<IActionResult> Delete(int id)
    {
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
