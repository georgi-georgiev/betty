using Betty.Cli.Presentation;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;

namespace Betty.Tests.Cli;

public sealed class MoneyFormatterTests
{
    [Fact]
    public void UsesConfiguredSymbol()
    {
        var formatter = new MoneyFormatter(Defaults.Currencies());

        Assert.Equal("$5.00", formatter.Format(new Money(5m, "USD")));
    }

    [Fact]
    public void FallsBackToCurrencyCode_WhenNoSymbolIsConfigured()
    {
        var currencies = Defaults.Currencies();
        currencies["EUR"] = new CurrencyOptions();

        Assert.Equal("EUR 5.00", new MoneyFormatter(currencies).Format(new Money(5m, "EUR")));
    }
}
