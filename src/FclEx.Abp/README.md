# FclEx.Abp

ABP integration helpers for FclEx applications.

## What Is Included

- `FclExAbpModule` for wiring FclEx conventions and caching into ABP modules.
- Conventional registration helpers (`OpenGenericConventionalRegistrar` and `GenericInterfaceConventionalRegistrar`).
- ABP service collection, service provider, configuration, and application initialization-context extensions.
- Null telemetry service implementations for suppressing ABP telemetry activity.
- Build-transitive props and targets that provide ABP-oriented generated usings.

## Usage Notes

- This package depends on `Volo.Abp.Core`, `FclEx.Caching`, `FclEx.DependencyInjection`, and `FclEx.Http`.
- Use it in ABP applications where FclEx conventions should participate in module startup.
- AspectCore-based interceptor attributes live in `FclEx.Aop`.
