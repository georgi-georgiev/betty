using Betty.Games.Configuration;
using Betty.SharedKernel.Currencies;
using Microsoft.Extensions.Options;

namespace Betty.Tests.Games;

public sealed class GameOptionsTests
{
    private static ValidateOptionsResult Validate(GameOptions options, CurrencyCatalog? currencies = null) =>
        new GameOptionsValidator(Options.Create(currencies ?? Defaults.Currencies())).Validate(null, options);

    [Fact]
    public void DefaultGameOptions_AreValid() => Assert.True(Validate(Defaults.Game()).Succeeded);

    [Fact]
    public void Weights_MustSumTo100()
    {
        var options = Defaults.Game();
        options.PayoutRules[0] = new PayoutRule { Name = "Loss", Weight = 60, MaxMultiplier = 0m };

        Assert.Contains("sum to 100", Validate(options).FailureMessage);
    }

    [Fact]
    public void NonPositiveWeight_IsRejected()
    {
        var options = Defaults.Game();
        options.PayoutRules.Add(new PayoutRule { Name = "Zero", Weight = 0, MaxMultiplier = 1m });

        Assert.True(Validate(options).Failed);
    }

    [Fact]
    public void InvalidBetLimits_AreRejected()
    {
        var options = Defaults.Game();
        options.BetLimits["USD"] = new BetLimits { Min = 10m, Max = 1m };
        Assert.True(Validate(options).Failed);

        options.BetLimits["USD"] = new BetLimits { Min = 0m, Max = 1m };
        Assert.True(Validate(options).Failed);
    }

    [Fact]
    public void BetLimits_ForUnconfiguredCurrency_AreRejected()
    {
        var options = Defaults.Game();
        options.BetLimits["EUR"] = new BetLimits { Min = 1m, Max = 10m };

        Assert.Contains("EUR", Validate(options).FailureMessage);
    }

    [Fact]
    public void BetLimits_WithTooMuchPrecision_AreRejected()
    {
        var options = Defaults.Game();
        options.BetLimits["USD"] = new BetLimits { Min = 1.005m, Max = 10m };

        Assert.True(Validate(options).Failed);
    }

    [Fact]
    public void InvalidMultipliers_AreRejected()
    {
        var negative = Defaults.Game();
        negative.PayoutRules[1] = new PayoutRule { Name = "SmallWin", Weight = 40, MinMultiplier = -1m, MaxMultiplier = 2m };
        Assert.True(Validate(negative).Failed);

        var inverted = Defaults.Game();
        inverted.PayoutRules[1] = new PayoutRule { Name = "SmallWin", Weight = 40, MinMultiplier = 3m, MaxMultiplier = 2m };
        Assert.True(Validate(inverted).Failed);

        var precise = Defaults.Game();
        precise.PayoutRules[1] = new PayoutRule { Name = "SmallWin", Weight = 40, MinMultiplier = 0.001m, MaxMultiplier = 2m };
        Assert.True(Validate(precise).Failed);
    }

    [Fact]
    public void RangedMultipliers_LeaveRoomForTheExclusiveRandomBound()
    {
        var options = Defaults.Game();
        options.PayoutRules[1] = new PayoutRule { Name = "SmallWin", Weight = 40, MinMultiplier = 1m, MaxMultiplier = 21474836.46m };
        Assert.True(Validate(options).Succeeded);

        options.PayoutRules[1] = new PayoutRule { Name = "SmallWin", Weight = 40, MinMultiplier = 1m, MaxMultiplier = 21474836.47m };
        Assert.True(Validate(options).Failed);
    }

    [Fact]
    public void NonPositiveVersion_IsRejected() =>
        Assert.True(Validate(new GameOptions
        {
            Version = 0,
            BetLimits = Defaults.Game().BetLimits,
            PayoutRules = Defaults.Game().PayoutRules
        }).Failed);
}
