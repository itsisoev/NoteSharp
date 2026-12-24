using Notes.Application.DTOs.Notes;

namespace Notes.Application.Interfaces;

public interface INoteService
{
    Task<NotesPage> GetNotesAsync(int page, int pageSize, string? search, CancellationToken cancellationToken);
    Task<NoteItem> CreateAsync(CreateNoteDto dto, CancellationToken cancellationToken);
    Task<NoteItem?> UpdateAsync(Guid id, UpdateNoteDto dto, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
