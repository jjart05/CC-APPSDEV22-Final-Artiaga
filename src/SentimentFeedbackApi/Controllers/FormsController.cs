using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentimentFeedbackApi.DTOs;
using SentimentFeedbackApi.Services;

namespace SentimentFeedbackApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class FormsController : ControllerBase
{
    private readonly IFeedbackService _service;

    public FormsController(IFeedbackService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<FeedbackFormDto>>> GetAll()
    {
        return Ok(await _service.GetFormsAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FeedbackFormDto>> GetById(int id)
    {
        var form = await _service.GetFormAsync(id);
        return form is null ? NotFound() : Ok(form);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<FeedbackFormDto>> Create([FromBody] FeedbackFormCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var created = await _service.CreateFormAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<FeedbackFormDto>> Update(int id, [FromBody] FeedbackFormUpdateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var updated = await _service.UpdateFormAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteFormAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
