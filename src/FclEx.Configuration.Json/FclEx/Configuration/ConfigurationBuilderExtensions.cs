namespace FclEx.Configuration;

public static class ConfigurationBuilderExtensions
{
    public static IConfigurationBuilder ReplaceDefaultAppSettings(this IConfigurationBuilder config, Action<IConfigurationBuilder> configure)
    {
        Check.NotNull(config);
        Check.NotNull(configure);

        var insertIndex = config.Sources.Count;
        for (var i = config.Sources.Count - 1; i >= 0; i--)
        {
            if (config.Sources[i] is not JsonConfigurationSource { Path: { Length: > 0 } path }
                || IsDefaultAppSettings(path) == false)
                continue;

            insertIndex = i;
            config.Sources.RemoveAt(i);
        }

        var temp = new ConfigurationBuilder();
        foreach (var (key, value) in config.Properties)
        {
            temp.Properties[key] = value;
        }

        configure(temp);

        foreach (var source in temp.Sources)
        {
            config.Sources.Insert(insertIndex++, source);
        }

        return config;
    }

    private static bool IsDefaultAppSettings(string path)
    {
        var name = Path.GetFileName(path);
        return name.Equals("appsettings.json", StringComparison.OrdinalIgnoreCase)
            || (name.StartsWith("appsettings.", StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
    }
}
