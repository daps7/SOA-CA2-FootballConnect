using FootballConnect.Constants;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/players")]
[Authorize]
public class PlayerController(IPlayerService playerService, IClubAccessService clubAccessService) : ControllerBase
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
        try
        {
            return Ok(await playerService.GetByClubIdAsync(clubId));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<ActionResult<PlayerDto>> Create(CreatePlayerDto dto)
    {
        if (!await clubAccessService.CanManageClubAsync(User, dto.ClubId))
        {
            return Forbid();
        }

        try
        {
            var player = await playerService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = player.PlayerId }, player);
        }
        catch (KeyNotFoundException)
        {
            return InvalidClub();
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Update(int id, UpdatePlayerDto dto)
    {
        var player = await playerService.GetByIdAsync(id);
        if (player is null)
        {
            return NotFound();
        }

        if (!await clubAccessService.CanManagePlayerAsync(User, id) ||
            !await clubAccessService.CanManageClubAsync(User, dto.ClubId))
        {
            return Forbid();
        }


        try
        {
            return await playerService.UpdateAsync(id, dto) ? NoContent() : NotFound();
        }
        catch (KeyNotFoundException)
        {
            return InvalidClub();
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var player = await playerService.GetByIdAsync(id);
        if (player is null)
        {
            return NotFound();
        }

        if (!await clubAccessService.CanManagePlayerAsync(User, id))
        {
            return Forbid();
        }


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
