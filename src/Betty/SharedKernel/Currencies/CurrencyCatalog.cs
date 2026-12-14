namespace Betty.SharedKernel.Currencies;

/// <summary>
/// Currencies the system accepts, keyed by code (case-insensitive). Bound from the <c>Currencies</c> section.
/// Every bounded context reads the same catalog; an extracted service gets its own copy of the section.
/// </summary>
public sealed class CurrencyCatalog : Dictionary<string, CurrencyOptions>
{
    public const string SectionName = "Currencies";

    public CurrencyCatalog() : base(StringComparer.OrdinalIgnoreCase)
    {
    }

    public int DecimalPlacesFor(string currency) => this[currency].DecimalPlaces;
}

public sealed class CurrencyOptions
{
    public int DecimalPlaces { get; init; } = 2;

    /// <summary>Shown before amounts. When empty, the currency code is used.</summary>
    public string Symbol { get; init; } = string.Empty;
}
