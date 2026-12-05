# FclEx.Caching

Cache abstractions, in-memory backend, named typed cache managers, System.Text.Json serialization, and `IDistributedCache` integration for FclEx.

## What Is Included

- `CacheValue<T>` and `CacheEntryOptions` for allocation-free lookup results, optional negative (null) caching, and expiration jitter.
- `ICache`, `ICache<T>`, `ISyncCache`, `ISyncCache<T>`, and `ICacheManager` for named, prefix-scoped cache access with in-process single-flight coalescing.
- `ICacheBackend`, `ISyncCacheBackend`, and `IPrefixCacheBackend` backend contracts along with the built-in `MemoryCacheBackend` backed by `Microsoft.Extensions.Caching.Memory`.
- `HybridCacheBackend`, `HybridCacheOptions`, and `ICacheBackplane` for multi-level (L1 + L2) caching with optional cross-node L1 invalidation broadcasts.
- `ICacheSerializer` and `SystemTextJsonCacheSerializer` built on `System.Text.Json` and `JsonHelper.DefaultOptions`.
- `DistributedCache` adapting `ICacheManager` to `Microsoft.Extensions.Caching.Distributed.IDistributedCache` with sliding and absolute expiration support.
- `MemoryCacheStore` for lightweight standalone in-memory caching without dependency injection.
- `IFclExCachingBuilder` and service registration extensions for configuring backends, serializers, and named caches.

## Usage Notes

- Register caching with `services.AddFclExCaching(...)`; it defaults to `MemoryCacheBackend` and `SystemTextJsonCacheSerializer`.
- Core cache abstractions (`ICache` / `ICache<T>`) are asynchronous-first. Backends that safely support synchronous access (such as `MemoryCacheBackend`) also implement `ISyncCache<T>`, accessible via `ICacheManager.GetSyncCache<T>(name)`.
- Redis support lives in `FclEx.Caching.Redis` and plugs in via `AddFclExCaching(b => b.UseRedis(...))` or `AddFclExCachingWithRedis(...)`.
