using Betty.SharedKernel;
using Betty.Wallets.Configuration;
using Betty.Wallets.Contracts;

namespace Betty.Tests.Wallets;

public sealed class WalletServiceTests
{
    [Fact]
    public async Task CreateWallet_StartsWithZeroBalanceInTheGivenCurrency()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi());

        var id = await f.Service.CreateWalletAsync("usd");

        var balance = await f.Service.GetBalanceAsync(id);
        Assert.Equal(Money.Zero("USD"), balance);
    }

    [Fact]
    public async Task CreateWallet_WithoutCurrency_UsesTheConfiguredDefault()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), options: new WalletOptions { DefaultCurrency = "CAD" });

        var id = await f.Service.CreateWalletAsync();

        Assert.Equal(Money.Zero("CAD"), await f.Service.GetBalanceAsync(id));
    }

    [Fact]
    public async Task NewWallet_HasZeroBalance()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi());

        Assert.Equal(0m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Deposit_IncreasesBalance()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi());

        var result = await f.Service.DepositAsync(f.Deposit(100m));

        Assert.True(result.IsSuccess);
        Assert.Equal(100m, result.Balance.Amount);
        Assert.Equal(100m, await f.BalanceAsync());
    }

    [Theory]
    [InlineData(0)]
    public async Task Deposit_OfZero_IsRejected(decimal amount)
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 50m);

        var result = await f.Service.DepositAsync(f.Deposit(amount));

        Assert.Equal(WalletError.InvalidAmount, result.Error);
        Assert.Equal(50m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Deposit_InAnotherCurrency_IsRejected()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 50m);
        var command = new DepositCommand(Guid.NewGuid(), f.WalletId, new Money(10m, "CAD"));

        var result = await f.Service.DepositAsync(command);

        Assert.Equal(WalletError.CurrencyMismatch, result.Error);
        Assert.Equal(50m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Deposit_ExceedingMaxBalance_IsRejected()
    {
        var capped = new WalletOptions { DefaultCurrency = "USD", MaxBalance = 100m };
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 60m, capped);

        var result = await f.Service.DepositAsync(f.Deposit(40.01m));

        Assert.Equal(WalletError.BalanceLimitExceeded, result.Error);
        Assert.Equal(WalletError.BalanceLimitExceeded, (await f.Service.DepositAsync(f.Deposit(decimal.MaxValue))).Error);
        Assert.Equal(60m, await f.BalanceAsync());
        Assert.True((await f.Service.DepositAsync(f.Deposit(40m))).IsSuccess);
    }

    [Fact]
    public async Task DepositLimit_AllowsFullWinningsButRejectsFurtherDepositsAboveLimit()
    {
        var capped = new WalletOptions { MaxBalance = 10m };
        var f = await WalletFixture.CreateAsync(new StubGamesApi(payout: 2m), 10m, capped);

        Assert.True((await f.Service.BetAsync(f.Bet(1m))).IsSuccess);
        Assert.Equal(WalletError.BalanceLimitExceeded, (await f.Service.DepositAsync(f.Deposit(1m))).Error);
        Assert.Equal(11m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Withdraw_DecreasesBalance()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);

        var result = await f.Service.WithdrawAsync(f.Withdraw(30m));

        Assert.True(result.IsSuccess);
        Assert.Equal(70m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Withdraw_EntireBalance_IsAllowed()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);

        Assert.True((await f.Service.WithdrawAsync(f.Withdraw(100m))).IsSuccess);
        Assert.Equal(0m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Withdraw_MoreThanBalance_IsRejectedAndPreservesBalance()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 50m);

        var result = await f.Service.WithdrawAsync(f.Withdraw(50.01m));

        Assert.Equal(WalletError.InsufficientFunds, result.Error);
        Assert.Equal(50m, result.Balance.Amount);
        Assert.Equal(50m, await f.BalanceAsync());
        Assert.Empty(await f.Service.GetTransactionsAsync(f.WalletId));
    }

    [Theory]
    [InlineData(5, 0, 95)]
    [InlineData(5, 7.5, 102.5)]
    [InlineData(5, 50, 145)]
    [InlineData(10, 100, 190)]
    public async Task Bet_NewBalance_IsOldMinusBetPlusWin(decimal bet, decimal win, decimal expected)
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(win), 100m);

        var result = await f.Service.BetAsync(f.Bet(bet));

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Balance.Amount);
        Assert.Equal(expected, await f.BalanceAsync());
        Assert.Equal(win, result.Game!.Payout.Amount);
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(10.01)]
    [InlineData(0)]
    public async Task Bet_OutsideLimits_IsRejectedWithoutPlaying(decimal bet)
    {
        var game = new StubGamesApi();
        var f = await WalletFixture.CreateAsync(game, 100m);

        var result = await f.Service.BetAsync(f.Bet(bet));

        Assert.False(result.IsSuccess);
        Assert.Equal(0, game.Plays);
        Assert.Equal(100m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Bet_WithInsufficientFunds_IsRejectedWithoutPlaying()
    {
        var game = new StubGamesApi(payout: 100m);
        var f = await WalletFixture.CreateAsync(game, 4m);

        var result = await f.Service.BetAsync(f.Bet(5m));

        Assert.Equal(WalletError.InsufficientFunds, result.Error);
        Assert.Equal(0, game.Plays);
        Assert.Equal(4m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Bet_OfEntireBalance_IsAllowed()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 5m);

        Assert.True((await f.Service.BetAsync(f.Bet(5m))).IsSuccess);
        Assert.Equal(0m, await f.BalanceAsync());
    }

    [Fact]
    public async Task Bet_OnUnknownGame_IsRejected()
    {
        var game = new StubGamesApi();
        var f = await WalletFixture.CreateAsync(game, 100m);

        var result = await f.Service.BetAsync(f.Bet(5m, gameId: "Roulette"));

        Assert.Equal(WalletError.UnknownGame, result.Error);
        Assert.Equal(0, game.Plays);
    }

    [Fact]
    public async Task Bet_GameFailure_PreservesBalanceAndRecordsNothing()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(failure: new InvalidOperationException("rng down")), 100m);
        var command = f.Bet(5m);

        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Service.BetAsync(command));

        Assert.Equal(100m, await f.BalanceAsync());
        Assert.Empty(await f.Service.GetTransactionsAsync(f.WalletId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Service.BetAsync(command));
        Assert.True((await f.Service.DepositAsync(f.Deposit(1m))).IsSuccess);
    }

    [Fact]
    public async Task Transactions_RecordEveryCommittedOperationWithBalancesAndGameDetail()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(payout: 15m));

        await f.Service.DepositAsync(f.Deposit(100m));
        await f.Service.BetAsync(f.Bet(5m));
        await f.Service.WithdrawAsync(f.Withdraw(20m));
        await f.Service.WithdrawAsync(f.Withdraw(1000m));

        var history = await f.Service.GetTransactionsAsync(f.WalletId);

        Assert.Equal(
            [TransactionType.Deposit, TransactionType.BetSettlement, TransactionType.Withdrawal],
            history.Select(t => t.Type));

        var bet = history[1];
        Assert.Equal(5m, bet.Amount.Amount);
        Assert.Equal(15m, bet.Payout!.Amount);
        Assert.Equal(100m, bet.BalanceBefore.Amount);
        Assert.Equal(110m, bet.BalanceAfter.Amount);
        Assert.NotNull(bet.Game);
        Assert.Equal(1, bet.Game!.ConfigurationVersion);
    }

    [Fact]
    public async Task Transactions_ReconcileWithBalance()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(payout: 3m));
        await f.Service.DepositAsync(f.Deposit(50m));
        for (var i = 0; i < 5; i++) await f.Service.BetAsync(f.Bet(2m));
        await f.Service.WithdrawAsync(f.Withdraw(10m));

        var history = await f.Service.GetTransactionsAsync(f.WalletId);

        var replayed = history.Sum(t => t.BalanceAfter.Amount - t.BalanceBefore.Amount);
        Assert.Equal(await f.BalanceAsync(), replayed);
        Assert.All(history.Zip(history.Skip(1)), p => Assert.Equal(p.First.BalanceAfter, p.Second.BalanceBefore));
    }

    [Fact]
    public async Task DuplicateDeposit_IsAppliedOnce()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi());
        var command = f.Deposit(40m);

        var first = await f.Service.DepositAsync(command);
        var second = await f.Service.DepositAsync(command);

        Assert.Equal(first, second);
        Assert.Equal(40m, await f.BalanceAsync());
        Assert.Single(await f.Service.GetTransactionsAsync(f.WalletId));
    }

    [Fact]
    public async Task DuplicateWithdrawal_ReturnsOriginalResultWithoutSecondDeduction()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);
        var command = f.Withdraw(30m);

        await f.Service.WithdrawAsync(command);
        var replay = await f.Service.WithdrawAsync(command);

        Assert.True(replay.IsSuccess);
        Assert.Equal(70m, replay.Balance.Amount);
        Assert.Equal(70m, await f.BalanceAsync());
    }

    [Fact]
    public async Task DuplicateBet_ReturnsOriginalPayoutAndPlaysOnce()
    {
        var game = new StubGamesApi(payout: 12m);
        var f = await WalletFixture.CreateAsync(game, 100m);
        var command = f.Bet(5m);

        var first = await f.Service.BetAsync(command);
        var replay = await f.Service.BetAsync(command);

        Assert.Equal(first, replay);
        Assert.Equal(1, game.Plays);
        Assert.Equal(107m, await f.BalanceAsync());
    }

    [Fact]
    public async Task SameRequestId_WithDifferentPayload_IsRejected()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);
        var requestId = Guid.NewGuid();

        await f.Service.WithdrawAsync(f.Withdraw(30m, requestId));
        var conflicting = await f.Service.WithdrawAsync(f.Withdraw(50m, requestId));
        var differentType = await f.Service.DepositAsync(f.Deposit(30m, requestId));

        Assert.Equal(WalletError.IdempotencyConflict, conflicting.Error);
        Assert.Equal(WalletError.IdempotencyConflict, differentType.Error);
        Assert.Equal(70m, await f.BalanceAsync());
    }

    [Fact]
    public async Task RejectedRequest_ReplaysTheSameRejection()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 10m);
        var command = f.Withdraw(50m);

        await f.Service.WithdrawAsync(command);
        await f.Service.DepositAsync(f.Deposit(100m));
        var replay = await f.Service.WithdrawAsync(command);

        Assert.Equal(WalletError.InsufficientFunds, replay.Error);
        Assert.True((await f.Service.WithdrawAsync(f.Withdraw(50m))).IsSuccess);
    }
}
