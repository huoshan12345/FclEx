# FclEx.Options

Options registration and lookup helpers for `Microsoft.Extensions.Options`.

## What Is Included

- `AddOptionsInstance<TOptions>(Func<IServiceProvider, string, TOptions>)` for registering a transient `InstanceOptionsFactory<TOptions>` that constructs options instances via a factory before running configured options, post-configuration, and validation callbacks.
- `AddOptionsInstance<TOptions>(TOptions)` for registering a prebuilt options instance as a singleton `IOptions<TOptions>` wrapper via `Options.Create`.
- `Configure<TOptions, TService>` overloads for configuring default or named options from a DI service.
- `GetOptions<T>` overloads on `IServiceProvider` for retrieving default (`IOptions<T>`) or named (`IOptionsMonitor<T>`) options without requiring a parameterless constructor.

## Usage Notes

- This package builds on `Microsoft.Extensions.Options` and `FclEx.Core`.
- Use the factory overload of `AddOptionsInstance` when options require constructor dependencies, named instances, reloads, or options configuration/validation callbacks.
- Prefer the built-in `AddOptions<TOptions>()` builder APIs when configuring options from multiple DI services.
