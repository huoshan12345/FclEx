# FclEx.Aop

AspectCore-based AOP helpers for FclEx applications.

## What Is Included

- `AddAop` extension for replacing `IServiceProviderFactory<IServiceCollection>` with AspectCore's `DynamicProxyServiceProviderFactory`.
- `LoginAndRetryAttribute` interceptor for authenticating and retrying failed `UserClient` operations.
- `ReturnValueCacheAttribute` interceptor for caching intercepted method return values through `FclEx.Caching`.

## Usage Notes

- This package targets `net8.0`, `net9.0`, `net10.0`, and `net11.0`.
- It builds on `AspectCore.Extensions.DependencyInjection`, `FclEx.Caching`, `FclEx.Http`, and `FclEx.Logging`.
- Enable AspectCore dynamic proxying in the host container (for example via `AddAop()` or `BuildDynamicProxyProvider()`) for the interceptor attributes to take effect.
