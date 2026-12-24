using Notes.Application.DTOs.Notes;
using Notes.Core.Entities;

namespace Notes.Application.Interfaces;

public interface IAppDbContext
{
    Task<List<NoteItem>> ReadNotesAsync(int offset, int limit, string? search, CancellationToken cancellationToken);
    ValueTask<Note?> FindNoteAsync(Guid id, CancellationToken cancellationToken);
    void AddNote(Note note);
    void RemoveNote(Note note);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
