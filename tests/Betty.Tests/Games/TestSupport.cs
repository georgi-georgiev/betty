using Betty.Games.Configuration;
using Betty.Games.Contracts;
using Betty.Games.Domain;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;

namespace Betty.Tests.Games;

/// <summary>Returns scripted values and checks each is in range.</summary>
public sealed class FakeRandomProvider(params int[] values) : IRandomProvider
{
    private readonly Queue<int> _values = new(values);

    public int Calls { get; private set; }

    public int Next(int minInclusive, int maxExclusive)
    {
        Calls++;
        var value = _values.Dequeue();

        if (value < minInclusive || value >= maxExclusive)
            throw new InvalidOperationException($"Scripted value {value} is outside [{minInclusive}, {maxExclusive}).");

        return value;
    }
}

/// <summary>Game double with a fixed payout.</summary>
public sealed class StubGame(decimal payout = 0m, string gameId = "ClassicSlot") : IGame
{
    public string Id => gameId;
    public int Plays { get; private set; }

    public BetRejection ValidateBet(Money bet) =>
        bet.Amount is >= 1m and <= 10m ? BetRejection.None : BetRejection.StakeOutOfLimits;

    public GameRoundResult Play(Money bet)
    {
        Plays++;
        return new GameRoundResult(Id, 1, bet, new Money(payout, bet.Currency, bet.DecimalPlaces), 0m, "Stub");
    }
}

public static class Defaults
{
    public static CurrencyCatalog Currencies() => new()
    {
        ["USD"] = new CurrencyOptions { DecimalPlaces = 2, Symbol = "$" },
        ["CAD"] = new CurrencyOptions { DecimalPlaces = 2, Symbol = "$" }
    };

    public static GameOptions Game() => new()
    {
        GameId = "ClassicSlot",
        Version = 1,
        BetLimits =
        {
            ["USD"] = new BetLimits { Min = 1m, Max = 10m },
            ["CAD"] = new BetLimits { Min = 1m, Max = 10m }
        },
        PayoutRules =
        [
            new PayoutRule { Name = "Loss", Weight = 50, MinMultiplier = 0m, MaxMultiplier = 0m },
            new PayoutRule { Name = "SmallWin", Weight = 40, MinMultiplier = 0.01m, MaxMultiplier = 2m },
            new PayoutRule { Name = "BigWin", Weight = 10, MinMultiplier = 2m, MaxMultiplier = 10m }
        ]
    };

    public static Money Usdm(decimal amount) => new(amount, "USD");
}
