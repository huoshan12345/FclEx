namespace FclEx.Aop;

[AttributeUsage(AttributeTargets.Method)]
public class ReturnValueCacheAttribute : AbstractInterceptorAttribute
{
    public const string CacheName = "ReturnValueCache";
    private static readonly MethodInfo _taskFromResult = typeof(Task).GetMethod(nameof(Task.FromResult))!;
    private static readonly ConcurrentDictionary<IServiceProvider, Context> _cache = new();

    private bool? _isStatic;
    public bool IsStatic
    {
        get => _isStatic ?? default;
        set => _isStatic = value;
    }

    private int? _expireSeconds;
    public int ExpireSeconds
    {
        get => _expireSeconds ?? default;
        set => _expireSeconds = value;
    }

    // null instance means a static key
    private string GetKey(MethodInfo method, object? instance, object?[] parameters, char? separator)
    {
        return StringBuilder.Build(m =>
        {
            m.Append(method.GetSignature());
            if (method.IsStatic == false && _isStatic != true)
            {
                m.Append(separator);
                m.Append(instance?.GetHashCode() ?? 0);
            }
            var hash = Hash(parameters);
            m.Append(separator);
            m.Append(hash);
        });

        static string Hash(object?[] parameters)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
            foreach (var parameter in parameters)
            {
                var value = parameter?.GetHashCode() ?? 0;
                var bytes = BitConverter.GetBytes(value);
                hash.AppendData(bytes);
            }
            return hash.GetHashAndReset().ToHex();
        }
    }

    public override async Task Invoke(AspectContext context, AspectDelegate next)
    {
        var method = context.ServiceMethod;
        var returnType = method.ReturnType;
        var provider = context.ServiceProvider;

        if (returnType == typeof(void)
            || returnType == typeof(Task)
            || returnType == typeof(ValueTask))
        {
            await context.Invoke(next);
            return;
        }

        var (cacheManager, logger) = GetContext(provider);
        var cache = cacheManager.GetCache(CacheName);

        var isAsync = context.IsAsync();
        var valueType = isAsync ? returnType.GenericTypeArguments[0] : returnType;

        // NOTE: we need to use context.Implementation instead of context.Proxy because we use the hashcode to identify the instance
        //      and the hashcode of the proxy is different from the hashcode of the implementation
        var key = GetKey(method, context.Implementation, context.Parameters, cacheManager.Options.Separator);

        var cached = await cache.TryGetAsync(key, valueType).NoCapture();
        if (!cached.HasValue)
        {
            await context.Invoke(next);
            var value = isAsync
                ? (object?)(await (dynamic)context.ReturnValue)
                : context.ReturnValue;

            CacheEntryOptions? entryOptions = _expireSeconds is null
                ? null
                : TimeSpan.FromSeconds(_expireSeconds.Value);

            await cache.TrySetAsync(key, value, valueType, entryOptions).NoCapture();

            Log(false);
            return;
        }

        var item = cached.Value;
        if (isAsync)
        {
            var returnTypeOfGeneric = returnType.GetGenericTypeDefinition();
            if (returnTypeOfGeneric == typeof(Task<>))
            {
                var m = _taskFromResult.MakeGenericMethod(valueType);
                context.ReturnValue = m.Invoke(null, [item]);
            }
            else if (returnTypeOfGeneric == typeof(ValueTask<>))
            {
                var m = typeof(ValueTask<>).MakeGenericType(valueType);
                context.ReturnValue = Activator.CreateInstance(m, [item]);
            }
            else
            {
                throw new InvalidOperationException("unknown return type: " + returnType.ShortName());
            }
        }
        else
        {
            context.ReturnValue = item;
        }

        Log(true);

        void Log(bool isHit)
        {
            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug("[{CacheName}][{CacheBackend}][{Method}]Cache {HitOrMiss}", CacheName, cache.BackendName, method.GetFullName(), isHit ? "hit" : "miss");
        }
    }

    private static Context GetContext(IServiceProvider provider)
    {
        return _cache.GetOrAdd(provider, static m =>
        {
            var logger = m.CreateLogger<ReturnValueCacheAttribute>();
            var cacheManager = m.GetRequiredService<ICacheManager>();
            return new Context(cacheManager, logger);
        });
    }

    internal sealed record Context(ICacheManager CacheManager, ILogger Logger);
}
