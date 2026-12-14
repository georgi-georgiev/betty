using Betty.SharedKernel.Currencies;

namespace Betty.Tests.SharedKernel;

public sealed class CurrencyCatalogTests
{
    [Fact]
    public void LooksUpCurrenciesIgnoringCase()
    {
        var catalog = new CurrencyCatalog { ["USD"] = new CurrencyOptions { DecimalPlaces = 3 } };

        Assert.Equal(3, catalog.DecimalPlacesFor("usd"));
    }

    [Fact]
    public void EmptyCatalog_IsRejected() =>
        Assert.True(new CurrencyCatalogValidator().Validate(null, new CurrencyCatalog()).Failed);

    [Fact]
    public void RejectsBadCurrencyDefinitions()
    {
        var catalog = new CurrencyCatalog
        {
            ["USD"] = new CurrencyOptions { DecimalPlaces = 12 },
            ["XX"] = new CurrencyOptions()
        };

        var result = new CurrencyCatalogValidator().Validate(null, catalog);

        Assert.True(result.Failed);
        Assert.Equal(2, result.Failures!.Count());
    }
}
