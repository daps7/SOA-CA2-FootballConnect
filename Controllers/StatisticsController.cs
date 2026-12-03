using FootballConnect.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FootballConnect.Controllers;

[ApiController]
[Route("api/statistics")]
[Authorize]
public class StatisticsController(IStatisticsService statisticsService) : ControllerBase
{
    [HttpGet("players")]
    public async Task<IActionResult> GetAllPlayerStatistics()
    {
        return Ok(await statisticsService.GetAllPlayerStatisticsAsync());
    }

    [HttpGet("players/{id:int}")]
    public async Task<IActionResult> GetPlayerStatistics(int id)
    {
        var statistics = await statisticsService.GetPlayerStatisticsAsync(id);
        return statistics is null ? NotFound() : Ok(statistics);
    }

    [HttpGet("top-scorers")]
    public async Task<IActionResult> GetTopScorers([FromQuery] int limit = 10)
    {
        try
        {
            return Ok(await statisticsService.GetTopScorersAsync(limit));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
