using FootballConnect.Constants;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/clubs")]
[Authorize]
public class ClubController : ControllerBase
{
    private readonly IClubService _clubService;

    private readonly IClubAccessService _clubAccessService;

    public ClubController(IClubService clubService, IClubAccessService clubAccessService)
    {
        _clubService = clubService;
        _clubAccessService = clubAccessService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ClubDto>>> GetAll()
    {
        var clubs = await _clubService.GetAllAsync();

        return Ok(clubs);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClubDto>> GetById(int id)
    {
        var club = await _clubService.GetByIdAsync(id);

        if (club == null)
        {
            return NotFound();
        }

        return Ok(club);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ClubDto>> Create(CreateClubDto clubDto)
    {
        var club = await _clubService.CreateAsync(clubDto);

        return CreatedAtAction(nameof(GetById), new { id = club.ClubId }, club);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrManager)]
    public async Task<IActionResult> Update(int id, UpdateClubDto clubDto)
    {
        if (await _clubService.GetByIdAsync(id) is null)
        {
            return NotFound();
        }

        if (!await _clubAccessService.CanManageClubAsync(User, id))
        {
            return Forbid();
        }

        var updated = await _clubService.UpdateAsync(id, clubDto);

        if (!updated)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _clubService.DeleteAsync(id);

            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 787 } ||
                  ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } sqliteException &&
                  sqliteException.Message.Contains("FOREIGN KEY constraint failed", StringComparison.Ordinal))
        {
            return Conflict(new
            {
                message = "Cannot delete a club with associated records."
            });
        }
    }
}
