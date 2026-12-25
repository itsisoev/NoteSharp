namespace Notes.Api.Common.Caching;

public interface ICacheInvalidator
{
    Task InvalidateAsync(string tags);
}