namespace FclEx.Sources.DependencyInjection;

internal class ServiceCollectionExtensionsSource
{
    private const int Max = 8;

    internal static SourceInfo Generate()
    {
        const string @namespace = "FclEx.DependencyInjection";
        const string className = "ServiceCollectionExtensions";

        using var builder = new SourceBuilder()
            .WriteGeneratedHeader()
            .WriteLine();

        // Namespace declaration
        builder.WriteNamespace(@namespace, true);

        // Class declaration
        builder.WriteLine($"public static partial class {className}")
            .WriteOpeningBracket();

        var registrations = new (string Prefix, string LifetimeName, bool IsTryAdd)[]
        {
            ("Add", "Singleton", false),
            ("Add", "Scoped", false),
            ("Add", "Transient", false),
            ("TryAdd", "Singleton", true),
            ("TryAdd", "Scoped", true),
            ("TryAdd", "Transient", true),
        };

        for (var i = 1; i <= Max; i++)
        {
            var depTypes = i == 1
                ? ["TDependency"]
                : Enumerable.Range(1, i).Select(m => $"TDependency{m}").ToArray();
            var types = depTypes.JoinWith(", ");

            var depVars = i == 1
                ? ["service"]
                : Enumerable.Range(1, i).Select(m => $"service{m}").ToArray();

            var dependencySummary = i == 1
                ? "a resolved <typeparamref name=\"TDependency\"/>"
                : "resolved dependencies";

            foreach (var (prefix, lifetimeName, isTryAdd) in registrations)
            {
                var methodName = prefix + lifetimeName;
                var lifetimeLower = lifetimeName.ToLowerInvariant();
                var summary = isTryAdd
                    ? $"Registers a {lifetimeLower} <typeparamref name=\"T\"/> service created by <paramref name=\"factory\"/> from {dependencySummary} if <typeparamref name=\"T\"/> is not already registered."
                    : $"Adds a {lifetimeLower} <typeparamref name=\"T\"/> service created by <paramref name=\"factory\"/> from {dependencySummary}.";

                builder.WriteLine("/// <summary>");
                builder.WriteLine($"/// {summary}");
                builder.WriteLine("/// </summary>");
                builder.WriteLine("/// <returns>The same <paramref name=\"services\"/> instance for chaining.</returns>");
                builder.WriteLine("/// <exception cref=\"ArgumentNullException\"><paramref name=\"services\"/> or <paramref name=\"factory\"/> is <see langword=\"null\"/>.</exception>");

                // NOTE: there is a "By" suffix.
                builder.WriteLine($"public static IServiceCollection {methodName}By<T, {types}>(this IServiceCollection services, Func<{types}, T> factory)");

                builder.Indent();
                builder.WriteLine("where T : class");
                foreach (var depType in depTypes)
                {
                    builder.WriteLine($"where {depType} : notnull");
                }
                builder.Unindent();

                builder.WriteOpeningBracket();

                builder.WriteLine("Check.NotNull(services);");
                builder.WriteLine("Check.NotNull(factory);");
                builder.WriteLine();

                builder.WriteLine($"services.{methodName}(s =>");
                builder.WriteOpeningBracket();

                for (var j = 0; j < i; j++)
                {
                    builder.WriteLine($"var {depVars[j]} = s.GetRequiredService<{depTypes[j]}>();");
                }
                builder.WriteLine($"return factory({depVars.JoinWith(", ")});");

                builder.Unindent();
                builder.WriteLine("});");

                builder.WriteLine("return services;");

                builder.WriteClosingBracket();
                builder.WriteLine();
            }
        }

        // End class declaration
        builder.WriteClosingBracket();

        var str = builder.ToString();
        return ($"{className}.g.cs", str);
    }
}
