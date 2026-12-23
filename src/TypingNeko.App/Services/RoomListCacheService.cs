using Microsoft.Extensions.Caching.Memory;
using TypingNeko.Application.Contracts;
using TypingNeko.Application.Services;

namespace TypingNeko.App.Services;

public sealed class RoomListCacheService(
    IMemoryCache cache,
    HypothesisSyncService syncService,
    HypothesisAccountService accountService)
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);

    public string GetCacheKey(Guid learnerId) => $"rooms:stored:{learnerId}";

    public IReadOnlyList<HypothesisRoomDto>? TryGet(Guid learnerId)
        => cache.TryGetValue(GetCacheKey(learnerId), out IReadOnlyList<HypothesisRoomDto>? rooms)
            ? rooms
            : null;

    public void Set(Guid learnerId, IReadOnlyList<HypothesisRoomDto> rooms)
        => cache.Set(GetCacheKey(learnerId), rooms, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = CacheLifetime
        });

    public void Invalidate(Guid learnerId) => cache.Remove(GetCacheKey(learnerId));

    public async Task<IReadOnlyList<HypothesisRoomDto>> LoadStoredAsync(
        Guid learnerId,
        IReadOnlyDictionary<string, int>? cachedActiveCounts,
        CancellationToken cancellationToken = default)
    {
        var cached = TryGet(learnerId);
        if (cached is not null) return cached;

        var token = await accountService.GetActiveCredentialAsync(learnerId);
        var result = await syncService.GetRoomsAsync(
            learnerId,
            token,
            cancellationToken,
            cachedActiveCounts);
        Set(learnerId, result.Rooms);
        return result.Rooms;
    }

    public async Task<IReadOnlyList<HypothesisRoomDto>> RefreshStoredAsync(
        Guid learnerId,
        IReadOnlyDictionary<string, int>? cachedActiveCounts,
        CancellationToken cancellationToken = default)
    {
        var rooms = await syncService.GetStoredRoomsAsync(learnerId, cancellationToken, cachedActiveCounts);
        Set(learnerId, rooms);
        return rooms;
    }
}
