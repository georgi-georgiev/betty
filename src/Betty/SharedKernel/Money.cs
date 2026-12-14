using System.Globalization;

namespace Betty.SharedKernel;

/// <summary>Non-negative amount in one currency. Mixing currencies is rejected; there is no conversion.</summary>
public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }
    public int DecimalPlaces { get; }

    public Money(decimal amount, string currency, int decimalPlaces = 2)
    {
        if (!TryValidate(amount, currency, decimalPlaces, out var error))
            throw new ArgumentException(error);

        Amount = amount;
        Currency = currency.ToUpperInvariant();
        DecimalPlaces = decimalPlaces;
    }

    public static bool TryCreate(decimal amount, string currency, int decimalPlaces, out Money? money)
    {
        if (TryValidate(amount, currency, decimalPlaces, out _))
        {
            money = new Money(amount, currency, decimalPlaces);
            return true;
        }

        money = null;
        return false;
    }

    public static Money Zero(string currency, int decimalPlaces = 2) => new(0m, currency, decimalPlaces);

    public bool IsZero => Amount == 0m;

    public Money Add(Money other)
    {
        EnsureCompatible(other);
        return new Money(Amount + other.Amount, Currency, DecimalPlaces);
    }

    public Money Subtract(Money other)
    {
        EnsureCompatible(other);

        if (other.Amount > Amount)
            throw new InvalidOperationException("Result would be negative.");

        return new Money(Amount - other.Amount, Currency, DecimalPlaces);
    }

    public bool IsCompatibleWith(Money other) =>
        Currency == other.Currency && DecimalPlaces == other.DecimalPlaces;

    public override string ToString() =>
        $"{Amount.ToString("F" + DecimalPlaces, CultureInfo.InvariantCulture)} {Currency}";

    private void EnsureCompatible(Money other)
    {
        if (!IsCompatibleWith(other))
            throw new InvalidOperationException("Incompatible currency or precision.");
    }

    private static bool TryValidate(decimal amount, string? currency, int decimalPlaces, out string error)
    {
        if (string.IsNullOrWhiteSpace(currency))
            error = "Currency is required.";
        else if (decimalPlaces is < 0 or > 8)
            error = "Unsupported number of decimal places.";
        else if (amount < 0)
            error = "Amount cannot be negative.";
        else if (decimal.Round(amount, decimalPlaces) != amount)
            error = "Amount has more decimal places than the currency allows.";
        else
            error = string.Empty;

        return error.Length == 0;
    }
}
