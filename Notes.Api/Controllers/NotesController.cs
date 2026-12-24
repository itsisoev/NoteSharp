using Microsoft.AspNetCore.Mvc;
using Notes.Api.DTOs.Notes;
using Notes.Core.Entities;
using Notes.Infrastructure.Data;

namespace Notes.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController: ControllerBase
{
    private readonly AppDbContext _context;

    public NotesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    [EndpointSummary("Создать заметку")]
    [ProducesResponseType<Note>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateNote([FromBody] CreateNoteDto dto)
    {
        var note = new Note
        {
            Title = dto.Title,
            Content = dto.Content
        };
        _context.Notes.Add(note);
        await _context.SaveChangesAsync();

        return StatusCode(201, note);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Обновить заметку")]
    [ProducesResponseType<Note>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateNote(Guid id, [FromBody] UpdateNoteDto dto)
    {
        var note = await _context.Notes.FindAsync(id);
        if(note == null)
        {
            return NotFound();
        }

        note.Title = dto.Title;
        note.Content = dto.Content;
        note.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(note);
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Удалить заметку")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNote(Guid id)
    {
        var note = await _context.Notes.FindAsync(id);
        if(note == null)
        {
            return NotFound();
        }

        _context.Notes.Remove(note);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}