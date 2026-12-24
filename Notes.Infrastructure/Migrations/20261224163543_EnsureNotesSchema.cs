using Microsoft.EntityFrameworkCore.Migrations;

namespace Notes.Infrastructure.Migrations;

public partial class EnsureNotesSchema : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // InitialCreate was empty, but older databases may already contain notes.
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS notes (
                "Id" uuid CONSTRAINT "PK_notes" PRIMARY KEY,
                "Title" varchar(200) NOT NULL,
                "Content" text NOT NULL,
                "CreatedAt" timestamptz NOT NULL,
                "UpdatedAt" timestamptz
            );
            ALTER TABLE notes ADD COLUMN IF NOT EXISTS "SearchVector" tsvector
                GENERATED ALWAYS AS (to_tsvector('simple', "Title" || ' ' || "Content")) STORED;
            CREATE INDEX IF NOT EXISTS "IX_notes_SearchVector" ON notes USING gin ("SearchVector");
            CREATE INDEX IF NOT EXISTS "IX_notes_CreatedAt_Id" ON notes ("CreatedAt", "Id");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // We cannot tell which objects existed before this migration.
        throw new NotSupportedException("Restore the previous schema from a backup to preserve existing notes.");
    }
}
