namespace Notes.Application.DTOs.Notes;

public record NotesPage(IReadOnlyList<NoteItem> Items, int Page, int PageSize, bool HasNextPage);

public record NoteItem(Guid Id, string Title, string Content, DateTime CreatedAt, DateTime? UpdatedAt);
