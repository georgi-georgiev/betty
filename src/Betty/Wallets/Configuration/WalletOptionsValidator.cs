using Betty.SharedKernel.Currencies;
using Microsoft.Extensions.Options;

namespace Betty.Wallets.Configuration;

public sealed class WalletOptionsValidator(IOptions<CurrencyCatalog> currencies) : IValidateOptions<WalletOptions>
{
    public ValidateOptionsResult Validate(string? name, WalletOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.DefaultCurrency) ||
            !currencies.Value.ContainsKey(options.DefaultCurrency))
            errors.Add($"Wallet:DefaultCurrency '{options.DefaultCurrency}' is not a configured currency.");

        if (options.MaxBalance <= 0)
            errors.Add("Wallet:MaxBalance must be positive.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
