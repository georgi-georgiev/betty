using Betty.SharedKernel.Currencies;
using Betty.Wallets.Configuration;
using Microsoft.Extensions.Options;

namespace Betty.Tests.Wallets;

public sealed class WalletOptionsTests
{
    private static ValidateOptionsResult Validate(WalletOptions options) =>
        new WalletOptionsValidator(Options.Create(Defaults.Currencies())).Validate(null, options);

    [Fact]
    public void Defaults_AreValid() => Assert.True(Validate(Defaults.Wallet()).Succeeded);

    [Fact]
    public void DefaultCurrency_MustBeInTheCurrencyCatalog() =>
        Assert.True(Validate(new WalletOptions { DefaultCurrency = "EUR" }).Failed);

    [Fact]
    public void MaxBalance_MustBePositive() =>
        Assert.True(Validate(new WalletOptions { MaxBalance = 0m }).Failed);
}
