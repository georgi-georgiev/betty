using Betty.Games.Configuration;
using Betty.Games.Contracts;
using Betty.Games.Domain;
using Betty.SharedKernel;

namespace Betty.Tests.Games;

public sealed class SlotGameTests
{
    private static SlotGame Create(FakeRandomProvider random, GameOptions? options = null) =>
        new(options ?? Defaults.Game(), new WeightedPayoutStrategy(options ?? Defaults.Game(), random));

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    public void LossRange_PaysNothing(int roll)
    {
        var result = Create(new FakeRandomProvider(roll)).Play(Defaults.Usdm(5m));

        Assert.Equal(0m, result.Payout.Amount);
        Assert.Equal("Loss", result.Outcome);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(89)]
    public void SmallWinRange_PaysMultiplierOfBet(int roll)
    {
        var result = Create(new FakeRandomProvider(roll, 150)).Play(Defaults.Usdm(5m));

        Assert.Equal("SmallWin", result.Outcome);
        Assert.Equal(1.5m, result.Multiplier);
        Assert.Equal(7.5m, result.Payout.Amount);
    }

    [Theory]
    [InlineData(90)]
    [InlineData(99)]
    public void BigWinRange_PaysMultiplierOfBet(int roll)
    {
        var result = Create(new FakeRandomProvider(roll, 800)).Play(Defaults.Usdm(5m));

        Assert.Equal("BigWin", result.Outcome);
        Assert.Equal(40m, result.Payout.Amount);
    }

    [Fact]
    public void MultiplierBounds_AreInclusive()
    {
        Assert.Equal(0.01m, Create(new FakeRandomProvider(50, 1)).Play(Defaults.Usdm(1m)).Multiplier);
        Assert.Equal(2.00m, Create(new FakeRandomProvider(50, 200)).Play(Defaults.Usdm(1m)).Multiplier);
        Assert.Equal(2.00m, Create(new FakeRandomProvider(90, 200)).Play(Defaults.Usdm(1m)).Multiplier);
        Assert.Equal(10.00m, Create(new FakeRandomProvider(90, 1000)).Play(Defaults.Usdm(1m)).Multiplier);
    }

    [Fact]
    public void Loss_DoesNotDrawAMultiplier()
    {
        var random = new FakeRandomProvider(10);
        Create(random).Play(Defaults.Usdm(5m));

        Assert.Equal(1, random.Calls);
    }

    [Fact]
    public void Payout_IsRoundedAwayFromZeroToCurrencyPrecision()
    {
        // 3.33 x 0.15 = 0.4995 -> 0.50
        var result = Create(new FakeRandomProvider(50, 15)).Play(Defaults.Usdm(3.33m));

        Assert.Equal(0.50m, result.Payout.Amount);
    }

    [Fact]
    public void Result_RecordsConfigurationVersionAndGame()
    {
        var options = Defaults.Game();
        var result = Create(new FakeRandomProvider(0), options).Play(Defaults.Usdm(1m));

        Assert.Equal(options.Version, result.ConfigurationVersion);
        Assert.Equal("ClassicSlot", result.GameId);
    }

    [Theory]
    [InlineData(1, BetRejection.None)]
    [InlineData(10, BetRejection.None)]
    [InlineData(0.99, BetRejection.StakeOutOfLimits)]
    [InlineData(10.01, BetRejection.StakeOutOfLimits)]
    public void BetLimits_AreInclusive(double amount, BetRejection expected) =>
        Assert.Equal(expected, Create(new FakeRandomProvider()).ValidateBet(Defaults.Usdm((decimal)amount)));

    [Fact]
    public void Currency_WithoutLimits_IsUnsupported() =>
        Assert.Equal(
            BetRejection.UnsupportedCurrency,
            Create(new FakeRandomProvider()).ValidateBet(new Money(5m, "EUR")));

    [Fact]
    public void Play_WithInvalidBet_ThrowsWithoutConsumingRandomness()
    {
        var random = new FakeRandomProvider();

        Assert.Throws<ArgumentOutOfRangeException>(() => Create(random).Play(Defaults.Usdm(11m)));
        Assert.Equal(0, random.Calls);
    }

    [Fact]
    public void ExtraRules_AreSupportedWithoutCodeChanges()
    {
        var options = new GameOptions
        {
            GameId = "ClassicSlot",
            Version = 2,
            BetLimits = { ["USD"] = new BetLimits { Min = 1m, Max = 10m } },
            PayoutRules =
            [
                new PayoutRule { Name = "Loss", Weight = 99, MinMultiplier = 0m, MaxMultiplier = 0m },
                new PayoutRule { Name = "Jackpot", Weight = 1, MinMultiplier = 20m, MaxMultiplier = 50m }
            ]
        };

        var result = Create(new FakeRandomProvider(99, 5000), options).Play(Defaults.Usdm(2m));

        Assert.Equal("Jackpot", result.Outcome);
        Assert.Equal(100m, result.Payout.Amount);
    }

    [Fact]
    public void Distribution_MatchesConfiguredWeights_Exhaustively()
    {
        // Walk every possible roll: exactly 50 / 40 / 10.
        var counts = new Dictionary<string, int>();

        for (var roll = 0; roll < 100; roll++)
        {
            var random = roll < 50 ? new FakeRandomProvider(roll) : new FakeRandomProvider(roll, roll < 90 ? 100 : 500);
            var outcome = Create(random).Play(Defaults.Usdm(1m)).Outcome;
            counts[outcome] = counts.GetValueOrDefault(outcome) + 1;
        }

        Assert.Equal(50, counts["Loss"]);
        Assert.Equal(40, counts["SmallWin"]);
        Assert.Equal(10, counts["BigWin"]);
    }

    [Fact]
    public void Play_UsesWhateverPayoutStrategyIsInjected()
    {
        var game = new SlotGame(Defaults.Game(), new FixedPayout(new PayoutDraw("Jackpot", 3m)));

        var result = game.Play(Defaults.Usdm(2m));

        Assert.Equal("Jackpot", result.Outcome);
        Assert.Equal(6m, result.Payout.Amount);
    }

    private sealed class FixedPayout(PayoutDraw draw) : IPayoutStrategy
    {
        public PayoutDraw Draw() => draw;
    }
}
