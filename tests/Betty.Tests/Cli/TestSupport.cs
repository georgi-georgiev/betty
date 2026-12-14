using Betty.Games.Contracts;
using Betty.Games.Domain;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;

namespace Betty.Tests.Cli;

/// <summary>Game double with a fixed payout, plugged into the real Games module.</summary>
public sealed class StubGame(decimal payout = 0m, string gameId = "ClassicSlot") : IGame
{
    public string Id => gameId;

    public BetRejection ValidateBet(Money bet) =>
        bet.Amount is >= 1m and <= 10m ? BetRejection.None : BetRejection.StakeOutOfLimits;

    public GameRoundResult Play(Money bet) =>
        new(Id, 1, bet, new Money(payout, bet.Currency, bet.DecimalPlaces), 0m, "Stub");
}

public static class Defaults
{
    public static CurrencyCatalog Currencies() => new()
    {
        ["USD"] = new CurrencyOptions { DecimalPlaces = 2, Symbol = "$" },
        ["CAD"] = new CurrencyOptions { DecimalPlaces = 2, Symbol = "$" }
    };
}

public sealed class FakeTimeProvider : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
}
