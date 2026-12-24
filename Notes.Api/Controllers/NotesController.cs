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