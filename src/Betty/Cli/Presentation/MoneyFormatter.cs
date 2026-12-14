using System.Globalization;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;

namespace Betty.Cli.Presentation;

public sealed class MoneyFormatter(CurrencyCatalog currencies)
{
    public string Format(Money money)
    {
        var number = money.Amount.ToString("F" + money.DecimalPlaces, CultureInfo.InvariantCulture);

        return currencies.TryGetValue(money.Currency, out var currency) && currency.Symbol.Length > 0
            ? currency.Symbol + number
            : $"{money.Currency} {number}";
    }
}
