# FclEx.Xunit.v3.SourceGenerator

Roslyn incremental source generator that emits `IXunitSerializable` implementations for types marked with `FclEx.Xunit.XunitSerializableAttribute`.

## What Is Included

- Incremental generator (`FclEx.Xunit.SourceGenerator`) scanning type declarations annotated with `[FclEx.Xunit.XunitSerializable]`.
- `XunitSerializableAttributeSource` for generating partial class, struct, and record `IXunitSerializable` serialization/deserialization boilerplate for xUnit v3.
- Linked source-building and Roslyn helper utilities shared with `FclEx.Core` and `FclEx.SourceGenerator`.

## Usage Notes

- This project targets `netstandard2.0` and sets `IsPackable=false`; its analyzer DLL is bundled inside the `FclEx.Xunit.v3` NuGet package rather than published separately.
- It is a compile-time Roslyn analyzer and is not referenced as a runtime dependency.
- Consumers enable this generator automatically by referencing `FclEx.Xunit.v3` and annotating partial test-data types with `[XunitSerializable]`.
