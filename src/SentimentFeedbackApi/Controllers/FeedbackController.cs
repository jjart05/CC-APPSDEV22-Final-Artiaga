using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentimentFeedbackApi.DTOs;
using SentimentFeedbackApi.Services;

namespace SentimentFeedbackApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class FeedbackController : ControllerBase
{
    private readonly IFeedbackService _service;
    private readonly ISentimentAiService _ai;

    public FeedbackController(IFeedbackService service, ISentimentAiService ai)
    {
        _service = service;
        _ai = ai;
    }

    [HttpGet]
    public async Task<ActionResult<List<FeedbackEntryDto>>> GetAll([FromQuery] int? formId = null)
    {
        return Ok(await _service.GetEntriesAsync(formId));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FeedbackEntryDto>> GetById(int id)
    {
        var entry = await _service.GetEntryAsync(id);
        return entry is null ? NotFound() : Ok(entry);
    }

    [HttpPost]
    public async Task<ActionResult<FeedbackEntryDto>> Create([FromBody] FeedbackEntryCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var created = await _service.CreateEntryAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FeedbackEntryDto>> Update(int id, [FromBody] FeedbackEntryUpdateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var updated = await _service.UpdateEntryAsync(id, dto);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteEntryAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>Admin classifies the message as Positive, Neutral, or Negative.</summary>
    [HttpPost("{id:int}/analyze")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<FeedbackEntryDto>> Analyze(int id)
    {
        var entry = await _service.GetEntryAsync(id);
        if (entry is null)
        {
            return NotFound();
        }

        try
        {
            var analysis = await _ai.AnalyzeFeedbackAsync(entry.Message);
            var saved = await _service.SaveAnalysisAsync(id, analysis);
            return Ok(saved);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "AI analysis failed.",
                detail = ex.Message
            });
        }
    }
}
