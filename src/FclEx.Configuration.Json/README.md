# FclEx.Configuration.Json

JSON configuration builder extensions for `Microsoft.Extensions.Configuration.Json`.

## What Is Included

- `ConfigurationBuilderExtensions.ReplaceDefaultAppSettings` for replacing default `appsettings.json` and `appsettings.<environment>.json` sources in place while preserving the relative precedence of surrounding sources such as user secrets, environment variables, and command-line arguments.
- An environment-scoped overload that matches only `appsettings.json` and `appsettings.{environmentName}.json`, leaving other `appsettings.*.json` files untouched.

## Usage Notes

- This package builds on `FclEx.Configuration` and uses `FclEx.Configuration.MissingSourceBehavior` (`Prepend`, `Append`, `Skip`, `Throw`) to control behavior when no matching default appsettings sources are present.
- Only `JsonConfigurationSource` entries with bare file names (no directory separators) are matched as default appsettings sources.
- When `SetBasePath`, `SetFileProvider`, or `SetFileLoadExceptionHandler` is called inside the `configure` callback, those settings apply to `FileConfigurationSource` entries added by the callback without mutating the outer builder's properties.
- When no matching sources exist, `ReplaceDefaultAppSettings` defaults to `MissingSourceBehavior.Prepend` so replacement sources stay below higher-precedence providers such as environment variables and command-line arguments.
