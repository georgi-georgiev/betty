using Microsoft.Extensions.Options;

namespace Betty.Cli.Hosting;

/// <summary>Turns a host start-up exception into the settings failures to show the user.</summary>
public static class StartupValidation
{
    /// <summary>
    /// The distinct validation failures in <paramref name="ex"/>, or an empty list when it is not
    /// purely a settings problem (the caller should then let it propagate).
    /// </summary>
    /// <remarks>
    /// When several validators fail, e.g. a bad currency catalog also fails the Games and
    /// Wallets validators that read it, the host throws an AggregateException, and the same
    /// message can appear more than once.
    /// </remarks>
    public static IReadOnlyList<string> Failures(Exception ex)
    {
        IEnumerable<Exception> inner = ex is AggregateException aggregate
            ? aggregate.Flatten().InnerExceptions
            : new[] { ex };

        var all = inner.ToList();
        if (all.Count == 0 || !all.All(e => e is OptionsValidationException))
            return [];

        return all.Cast<OptionsValidationException>()
            .SelectMany(e => e.Failures)
            .Distinct()
            .ToList();
    }
}
