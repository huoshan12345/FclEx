# FclEx.Caching.Redis

`StackExchange.Redis`-backed cache backend and typed Redis collection wrappers for `FclEx.Caching`.

## What Is Included

- `IRedisConnectionProvider` and `RedisConnectionProvider` for lazy, thread-safe `IConnectionMultiplexer` management supporting `ConfigurationOptions`, connection strings, external multiplexer factories, key prefixes, and proper disposal.
- `RedisCacheBackend` implementing `IPrefixCacheBackend` directly on `StackExchange.Redis` with batched `MGET`, pipelined writes, and `SCAN`-based prefix clearing.
- `RedisCacheBackplane` implementing `ICacheBackplane` over Redis Pub/Sub for multi-node `HybridCacheBackend` (L1 memory + L2 Redis) invalidation.
- `IRedisManager` and `RedisManager` for resolving named, typed Redis collections (`IRedisHash<T>`, `IRedisList<T>`, `IRedisSet<T>`, and `IRedisSortedSet<T>`) with Redis command naming and unified `ICacheSerializer` serialization.
- `UseRedis`, `UseRedisBackplane`, `UseRedisHybrid`, `AddRedisBackend`, `AddFclExCachingWithRedis`, and `AddFclExCachingWithRedisHybrid` dependency injection extensions.

## Usage Notes

- Call `builder.UseRedis(...)` inside `services.AddFclExCaching(...)` (or call `services.AddFclExCachingWithRedis(...)`) to use Redis as the default cache backend and register `IRedisManager`.
- Use `.AddRedisBackend(name, ...)` to register a named Redis backend alongside the default in-memory backend and route specific caches to it via `CacheOptions.BackendName`.
- `RedisCacheBackend` is intentionally asynchronous-only to avoid `StackExchange.Redis` synchronous timeout and thread-pool starvation issues.
