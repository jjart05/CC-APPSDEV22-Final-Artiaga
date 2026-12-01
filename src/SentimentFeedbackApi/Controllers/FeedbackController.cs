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
    private readonly ILogger<FeedbackController> _logger;

    public FeedbackController(IFeedbackService service, ISentimentAiService ai, ILogger<FeedbackController> logger)
    {
        _service = service;
        _ai = ai;
        _logger = logger;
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
            var analyzed = await TryAnalyzeAsync(created);
            return CreatedAtAction(nameof(GetById), new { id = analyzed.Id }, analyzed);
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

        return Ok(await TryAnalyzeAsync(updated));
    }

    /// <summary>
    /// Classifies the message as Positive, Neutral, or Negative and stores topics plus a short summary.
    /// If the LLM is offline the entry stays Pending so the submit still succeeds.
    /// </summary>
    private async Task<FeedbackEntryDto> TryAnalyzeAsync(FeedbackEntryDto entry)
    {
        try
        {
            var analysis = await _ai.AnalyzeFeedbackAsync(entry.Message);
            return await _service.SaveAnalysisAsync(entry.Id, analysis) ?? entry;
        }
        catch (Exception ex)
        {
            // Keep the saved feedback. The detail page can retry with Analyze.
            _logger.LogWarning(ex, "AI analysis skipped for entry {Id}", entry.Id);
            return entry;
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteEntryAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>Calls the free LLM (Groq or Ollama) and persists sentiment/topics/summary.</summary>
    [HttpPost("{id:int}/analyze")]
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
