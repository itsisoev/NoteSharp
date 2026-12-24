using Notes.Application.Interfaces;
using Notes.Application.DTOs.Notes;
using NpgsqlTypes;
using Microsoft.EntityFrameworkCore;
using Notes.Core.Entities;

namespace Notes.Infrastructure.Data;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(
        DbContextOptions<AppDbContext> options
    ) : base(options)
    {
    }

    public DbSet<Note> Notes => Set<Note>();

    public Task<List<NoteItem>> ReadNotesAsync(int offset, int limit, string? search, CancellationToken cancellationToken)
    {
        var query = Notes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(note =>
                EF.Property<NpgsqlTsVector>(note, "SearchVector")
                    .Matches(EF.Functions.PlainToTsQuery("simple", term)));
        }

        return query
            .OrderByDescending(note => note.CreatedAt)
            .ThenByDescending(note => note.Id)
            .Skip(offset)
            .Take(limit)
            .Select(note => new NoteItem(note.Id, note.Title, note.Content, note.CreatedAt, note.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public ValueTask<Note?> FindNoteAsync(Guid id, CancellationToken cancellationToken) =>
        Notes.FindAsync([id], cancellationToken);

    public void AddNote(Note note) => Notes.Add(note);

    public void RemoveNote(Note note) => Notes.Remove(note);

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly
        );
    }
}
