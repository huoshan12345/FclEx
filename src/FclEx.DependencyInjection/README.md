# FclEx.DependencyInjection

Dependency-injection conveniences for `Microsoft.Extensions.DependencyInjection.Abstractions`.

## What Is Included

- Service registration helpers (`Add<T, TImpl>`, `TryAdd<T, TImpl>`, and source-generated `Add*By` / `TryAdd*By` factory overloads for 1 to 8 dependencies).
- Predicate-based service removal (`RemoveAll`).
- In-place service decoration (`Decorate<T>`) backed by private keyed registrations.
- Structural `ServiceDescriptorEqualityComparer` supporting both non-keyed and keyed registrations.
- Scope resolution helper (`IServiceScope.GetRequiredService<T>`).

## Usage Notes

- This package depends only on `Microsoft.Extensions.DependencyInjection.Abstractions` and does not pull in a concrete DI container implementation.
- `Decorate<T>` relies on `IKeyedServiceProvider` at runtime so the DI container continues managing the inner service's lifetime and disposal natively.
