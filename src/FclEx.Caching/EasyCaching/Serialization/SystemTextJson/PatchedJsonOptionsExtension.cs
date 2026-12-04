namespace EasyCaching.Serialization.SystemTextJson;

internal sealed class PatchedJsonOptionsExtension : IEasyCachingOptionsExtension
{
    private readonly string _name;
    private readonly Action<JsonSerializerOptions> _configure;

    public PatchedJsonOptionsExtension(string name, Action<JsonSerializerOptions>? configure)
    {
        _name = name;
        _configure = configure ?? (m => { });
    }

    public void AddServices(IServiceCollection services)
    {
        services.AddOptions();
        services.AddOptionsInstance<JsonSerializerOptions>((_, _) => JsonHelper.GetOptions());
        services.Configure(_name, _configure);
        services.AddSingleton<IEasyCachingSerializer, PatchedJsonSerializer>(x =>
        {
            var optionsMon = x.GetRequiredService<IOptionsMonitor<JsonSerializerOptions>>();
            var options = optionsMon.Get(_name);
            return new PatchedJsonSerializer(_name, options);
        });
    }
}