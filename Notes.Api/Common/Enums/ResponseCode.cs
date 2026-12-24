namespace Notes.Api.Common.Enums;

public enum ResponseCode
{
    // General
    Success,
    ValidationError,
    InternalServerError,

    // Notes
    NoteCreated,
    NoteUpdated,
    NoteDeleted,
    NoteFound,
    NotesRetrieved,
    NoteNotFound
}