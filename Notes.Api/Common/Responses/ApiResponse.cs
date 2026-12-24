using Notes.Api.Common.Enums;

namespace Notes.Api.Common.Responses;

public class ApiResponse<T>
{
    public T? Data { get; set; }
    public int StatusCode { get; set; }
    public ResponseCode Code { get; set; }
    public ResponseMessage Message { get; set; }
}