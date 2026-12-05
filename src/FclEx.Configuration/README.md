# FclEx.Configuration

Configuration builder extensions for `Microsoft.Extensions.Configuration`.

## What Is Included

- `ConfigurationBuilderExtensions.ReplaceSources` for replacing matching `IConfigurationSource` entries in place while preserving the relative precedence of surrounding sources.
- `MissingSourceBehavior` (`Prepend`, `Append`, `Skip`, `Throw`) to control behavior when no matching sources are present.

## Usage Notes

- The `configure` callback runs on a temporary `IConfigurationBuilder` initialized with a shallow copy of the target builder's `Properties`; mutations to the temporary builder's `Properties` are not copied back to the target builder.
- `configure` executes before matched sources are removed, so exceptions thrown by `configure` leave the target builder's `Sources` unchanged.
- When no matching sources exist, `ReplaceSources` defaults to `MissingSourceBehavior.Prepend`.
