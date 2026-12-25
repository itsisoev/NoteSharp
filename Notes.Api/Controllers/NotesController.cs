using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Notes.Application.DTOs.Notes;
using Notes.Application.Interfaces;
using Notes.Api.Common.Enums;
using Notes.Api.Common.Responses;
using Microsoft.AspNetCore.OutputCaching;

namespace Notes.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController(INoteService service, IOutputCacheStore cacheStore) : ControllerBase
{
    [HttpGet]
    [OutputCache(Duration = 3600, Tags = new[] { "notes" })]
    [EndpointSummary("Получить страницу заметок с поиском по словам")]
    [ProducesResponseType<ApiResponse<NotesPage>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetNotes(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 10,
        [FromQuery, MaxLength(200)] string? search = null)
    {
        var result = await service.GetNotesAsync(page, pageSize, search, cancellationToken);
        return Ok(new ApiResponse<NotesPage>
        {
            Data = result,
            StatusCode = StatusCodes.Status200OK,
            Code = ResponseCode.NotesRetrieved,
            Message = ResponseMessage.Success
        });
    }

    [HttpPost]
    [EndpointSummary("Создать заметку")]
    [ProducesResponseType<ApiResponse<NoteItem>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateNote([FromBody] CreateNoteDto dto, CancellationToken cancellationToken)
    {
        var note = await service.CreateAsync(dto, cancellationToken);

        await InvalidateCacheAsync();

        var response = new ApiResponse<NoteItem>
        {
            Data = note,
            StatusCode = StatusCodes.Status201Created,
            Code = ResponseCode.NoteCreated,
            Message = ResponseMessage.Created
        };

        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Обновить заметку")]
    [ProducesResponseType<ApiResponse<NoteItem>>(200)]
    [ProducesResponseType<ApiResponse<NoteItem>>(404)]
    public async Task<IActionResult> UpdateNote(
        Guid id, [FromBody] UpdateNoteDto dto, CancellationToken cancellationToken)
    {
        var note = await service.UpdateAsync(id, dto, cancellationToken);

        if (note == null)
        {
            return NotFound(new ApiResponse<NoteItem>
            {
                Data = null,
                StatusCode = StatusCodes.Status404NotFound,
                Code = ResponseCode.NoteNotFound,
                Message = ResponseMessage.NotFound
            });
        }
         
        await InvalidateCacheAsync();

        return Ok(new ApiResponse<NoteItem>
        {
            Data = note,
            StatusCode = StatusCodes.Status200OK,
            Code = ResponseCode.NoteUpdated,
            Message = ResponseMessage.Updated
        });
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Удалить заметку")]
    [ProducesResponseType<ApiResponse<object>>(200)]
    [ProducesResponseType<ApiResponse<object>>(404)]
    public async Task<IActionResult> DeleteNote(Guid id, CancellationToken cancellationToken)
    {
        if (!await service.DeleteAsync(id, cancellationToken))
        {
            return NotFound(new ApiResponse<object>
            {
                Data = null,
                StatusCode = StatusCodes.Status404NotFound,
                Code = ResponseCode.NoteNotFound,
                Message = ResponseMessage.NotFound
            });
        }

        await InvalidateCacheAsync();

        return Ok(new ApiResponse<object>
        {
            Data = null,
            StatusCode = StatusCodes.Status200OK,
            Code = ResponseCode.NoteDeleted,
            Message = ResponseMessage.Deleted
        });
    }

    private async Task InvalidateCacheAsync()
    {
        await cacheStore.EvictByTagAsync(
            "notes",
            CancellationToken.None
        );
    }
}
