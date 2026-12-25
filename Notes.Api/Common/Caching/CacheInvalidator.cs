using Microsoft.AspNetCore.OutputCaching;

namespace Notes.Api.Common.Caching;

public sealed class CacheInvalidator(
    IOutputCacheStore cacheStore
) : ICacheInvalidator
{
    public Task InvalidateAsync(string tag)
    {
        return cacheStore
            .EvictByTagAsync(tag, CancellationToken.None)
            .AsTask();
    }
}