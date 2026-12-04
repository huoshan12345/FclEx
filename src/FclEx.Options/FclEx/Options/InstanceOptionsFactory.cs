namespace FclEx.Options;

/// <summary>
/// An <see cref="OptionsFactory{TOptions}"/> that creates new <typeparamref name="TOptions"/> instances using a
/// caller-supplied factory delegate before applying configured <see cref="IConfigureOptions{TOptions}"/>,
/// <see cref="IPostConfigureOptions{TOptions}"/>, and <see cref="IValidateOptions{TOptions}"/> services.
/// </summary>
/// <typeparam name="TOptions">The type of options being created.</typeparam>
public class InstanceOptionsFactory<TOptions> : OptionsFactory<TOptions> where TOptions : class
{
    private readonly IServiceProvider _provider;
    private readonly Func<IServiceProvider, string, TOptions> _optionFactory;

    /// <summary>
    /// Initializes a new instance of <see cref="InstanceOptionsFactory{TOptions}"/>.
    /// </summary>
    /// <param name="provider">
    /// The service provider used to resolve options configuration and validation services and passed to
    /// <paramref name="optionFactory"/>.
    /// </param>
    /// <param name="optionFactory">
    /// A factory delegate that creates a new <typeparamref name="TOptions"/> instance for a given options name.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="provider"/> or <paramref name="optionFactory"/> is <see langword="null"/>.
    /// </exception>
    public InstanceOptionsFactory(
        IServiceProvider provider,
        Func<IServiceProvider, string, TOptions> optionFactory)
        : base(
            Check.NotNull(provider).GetServices<IConfigureOptions<TOptions>>(),
            provider.GetServices<IPostConfigureOptions<TOptions>>(),
            provider.GetServices<IValidateOptions<TOptions>>())
    {
        _provider = provider;
        _optionFactory = Check.NotNull(optionFactory);
    }

    /// <inheritdoc />
    protected override TOptions CreateInstance(string name)
    {
        return _optionFactory.Invoke(_provider, name);
    }
}
