using Microsoft.Extensions.Options;

namespace Betty.SharedKernel.Currencies;

public sealed class CurrencyCatalogValidator : IValidateOptions<CurrencyCatalog>
{
    public ValidateOptionsResult Validate(string? name, CurrencyCatalog options)
    {
        var errors = new List<string>();

        if (options.Count == 0)
            errors.Add("Currencies must define at least one currency.");

        foreach (var (code, currency) in options)
        {
            if (code.Length != 3 || !code.All(char.IsLetter))
                errors.Add($"Currency code '{code}' must be a 3-letter code.");

            if (currency.DecimalPlaces is < 0 or > 8)
                errors.Add($"Currency '{code}': DecimalPlaces must be between 0 and 8.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
