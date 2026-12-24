using Notes.Application.DTOs.Notes;
using Notes.Application.Interfaces;
using Notes.Core.Entities;

namespace Notes.Application.Services;

public class NoteService(IAppDbContext context) : INoteService
{
    public async Task<NotesPage> GetNotesAsync(
        int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        var offset = (page - 1) * pageSize;
        var items = await context.ReadNotesAsync(offset, pageSize + 1, search, cancellationToken);
        var hasNextPage = items.Count > pageSize;
        if (hasNextPage)
            items.RemoveAt(pageSize);

        return new NotesPage(items, page, pageSize, hasNextPage);
    }

    public async Task<NoteItem> CreateAsync(CreateNoteDto dto, CancellationToken cancellationToken)
    {
        var note = new Note { Title = dto.Title, Content = dto.Content };
        context.AddNote(note);
        await context.SaveChangesAsync(cancellationToken);
        return ToItem(note);
    }

    public async Task<NoteItem?> UpdateAsync(Guid id, UpdateNoteDto dto, CancellationToken cancellationToken)
    {
        var note = await context.FindNoteAsync(id, cancellationToken);
        if (note is null)
            return null;

        note.Title = dto.Title;
        note.Content = dto.Content;
        note.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return ToItem(note);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var note = await context.FindNoteAsync(id, cancellationToken);
        if (note is null)
            return false;

        context.RemoveNote(note);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static NoteItem ToItem(Note note) =>
        new(note.Id, note.Title, note.Content, note.CreatedAt, note.UpdatedAt);
}
