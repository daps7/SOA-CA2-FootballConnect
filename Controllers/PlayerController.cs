using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/players")]
public class PlayerController(IPlayerService playerService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PlayerDto>>> GetAll()
    {
        return Ok(await playerService.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlayerDto>> GetById(int id)
    {
        var player = await playerService.GetByIdAsync(id);
        return player is null ? NotFound() : Ok(player);
    }

    [HttpGet("/api/clubs/{clubId:int}/players")]
    public async Task<ActionResult<IEnumerable<PlayerDto>>> GetByClub(int clubId)
    {
        var squad = await playerService.GetByClubIdAsync(clubId);
        return squad is null ? NotFound() : Ok(squad);
    }

    [HttpPost]
    public async Task<ActionResult<PlayerDto>> Create(CreatePlayerDto dto)
    {
        var player = await playerService.CreateAsync(dto);
        if (player is null)
        {
            return InvalidClub();
        }

        return CreatedAtAction(nameof(GetById), new { id = player.PlayerId }, player);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdatePlayerDto dto)
    {
        return await playerService.UpdateAsync(id, dto) switch
        {
            PlayerUpdateResult.PlayerNotFound => NotFound(),
            PlayerUpdateResult.ClubNotFound => InvalidClub(),
            _ => NoContent()
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            return await playerService.DeleteAsync(id) ? NoContent() : NotFound();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 787 } ||
                  ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } sqliteException &&
                  sqliteException.Message.Contains("FOREIGN KEY constraint failed", StringComparison.Ordinal))
        {
            return Conflict(new { message = "Cannot delete a player with associated records." });
        }
    }

    private ActionResult InvalidClub()
    {
        ModelState.AddModelError(nameof(CreatePlayerDto.ClubId), "The selected club does not exist.");
        return ValidationProblem(ModelState);
    }
}
