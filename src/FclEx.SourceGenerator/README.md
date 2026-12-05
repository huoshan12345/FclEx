# FclEx.SourceGenerator

Internal Roslyn incremental source generator used at build time by FclEx packages.

## What Is Included

- Assembly-targeted `IIncrementalGenerator` dispatching code generation for `FclEx.Core`, `FclEx.Core.Tests`, `FclEx.DependencyInjection`, `FclEx.Http`, `FclEx.Abp`, and `FclEx.Xunit.v3`.
- Generated extension overloads and helpers, including `FclEx.Core` numeric/tuple/bytes/reflection/event/hash/Unicode/media-type sources, `FclEx.DependencyInjection` `Add*By` and `TryAdd*By` overloads, `FclEx.Http` `HttpClientBuilder` helpers, `FclEx.Abp` global usings, and `FclEx.Xunit.v3` extension and theory-data-row overloads.
- Shared generator utilities (`SourceInfo`, `AnalyzerConfigOptionsProviderExtensions`, and string helpers) paired with `SourceBuilder` from `FclEx.Core`.

## Usage Notes

- This project targets `netstandard2.0` and sets `IsPackable=false`; it is not published as a standalone NuGet package.
- Consuming projects inside this repository reference it with `OutputItemType="Analyzer"` and `ReferenceOutputAssembly="false"`.
- Generated files are emitted to disk during builds for projects that import `build/EmitGeneratedFiles.props`.
