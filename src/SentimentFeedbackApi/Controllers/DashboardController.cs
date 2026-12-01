using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentimentFeedbackApi.DTOs;
using SentimentFeedbackApi.Services;

namespace SentimentFeedbackApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IFeedbackService _service;
    private readonly ISentimentAiService _ai;

    public DashboardController(IFeedbackService service, ISentimentAiService ai)
    {
        _service = service;
        _ai = ai;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStatsDto>> GetStats()
    {
        return Ok(await _service.GetDashboardStatsAsync());
    }

    [HttpPost("summary")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<DashboardStatsDto>> GenerateExecutiveSummary()
    {
        var stats = await _service.GetDashboardStatsAsync();
        var analyzed = (await _service.GetEntriesAsync())
            .Where(e => !e.Sentiment.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (analyzed.Count == 0)
        {
            return BadRequest(new { message = "No analyzed feedback yet. Analyze entries first." });
        }

        try
        {
            stats.ExecutiveSummary = await _ai.GenerateExecutiveSummaryAsync(analyzed);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "Executive summary failed.",
                detail = ex.Message
            });
        }
    }
}
