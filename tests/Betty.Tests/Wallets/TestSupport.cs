using Betty.Games.Contracts;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;
using Betty.Wallets.Application;
using Betty.Wallets.Configuration;
using Betty.Wallets.Contracts;
using Betty.Wallets.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Betty.Tests.Wallets;

/// <summary>
/// Stand-in for the Games context, seen only through its contract: one game with a fixed payout, or a failure.
/// </summary>
public sealed class StubGamesApi(decimal payout = 0m, Exception? failure = null, string gameId = "ClassicSlot")
    : IGamesApi
{
    private int _plays;

    public int Plays => Volatile.Read(ref _plays);

    public Task<GameInfo> GetDefaultGameAsync(CancellationToken ct = default) => Task.FromResult(new GameInfo(gameId));

    public Task<GameInfo?> FindGameAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(IsKnown(id) ? new GameInfo(gameId) : null);

    public Task<BetRejection> ValidateBetAsync(string id, Money stake, CancellationToken ct = default) =>
        Task.FromResult(
            !IsKnown(id) ? BetRejection.UnknownGame
            : stake.Amount is >= 1m and <= 10m ? BetRejection.None
            : BetRejection.StakeOutOfLimits);

    public Task<GameRoundResult> PlayRoundAsync(PlayRoundRequest request, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _plays);

        if (failure is not null)
            throw failure;

        var stake = request.Stake;
        return Task.FromResult(new GameRoundResult(
            gameId, 1, stake, new Money(payout, stake.Currency, stake.DecimalPlaces), 0m, "Stub"));
    }

    private bool IsKnown(string id) => string.Equals(id, gameId, StringComparison.OrdinalIgnoreCase);
}

public static class Defaults
{
    public static CurrencyCatalog Currencies() => new()
    {
        ["USD"] = new CurrencyOptions { DecimalPlaces = 2, Symbol = "$" },
        ["CAD"] = new CurrencyOptions { DecimalPlaces = 2, Symbol = "$" }
    };

    public static WalletOptions Wallet() => new() { DefaultCurrency = "USD" };

    public static Money Usdm(decimal amount) => new(amount, "USD");
}

public sealed class FakeTimeProvider : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
}

/// <summary>A service over a fresh in-memory repository with one wallet.</summary>
public sealed class WalletFixture
{
    public InMemoryWalletRepository Repository { get; } = new();
    public Guid WalletId { get; } = Guid.NewGuid();
    public WalletService Service { get; }

    private WalletFixture(IGamesApi games, WalletOptions? options)
    {
        Service = new WalletService(
            Repository,
            games,
            Options.Create(options ?? Defaults.Wallet()),
            Options.Create(Defaults.Currencies()),
            new FakeTimeProvider(),
            NullLogger<WalletService>.Instance);
    }

    public static async Task<WalletFixture> CreateAsync(IGamesApi games, decimal balance = 0m, WalletOptions? options = null)
    {
        var fixture = new WalletFixture(games, options);
        await fixture.Repository.CreateAsync(fixture.WalletId, Defaults.Usdm(balance));
        return fixture;
    }

    public async Task<decimal> BalanceAsync() => (await Repository.GetAsync(WalletId)).Balance.Amount;

    public DepositCommand Deposit(decimal amount, Guid? requestId = null) =>
        new(requestId ?? Guid.NewGuid(), WalletId, Defaults.Usdm(amount));

    public WithdrawCommand Withdraw(decimal amount, Guid? requestId = null) =>
        new(requestId ?? Guid.NewGuid(), WalletId, Defaults.Usdm(amount));

    public BetCommand Bet(decimal amount, Guid? requestId = null, string gameId = "ClassicSlot") =>
        new(requestId ?? Guid.NewGuid(), WalletId, Defaults.Usdm(amount), gameId);
}
