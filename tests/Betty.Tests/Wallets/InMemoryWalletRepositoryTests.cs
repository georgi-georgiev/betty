using Betty.SharedKernel;
using Betty.Wallets.Contracts;
using Betty.Wallets.Domain;
using Betty.Wallets.Infrastructure;

namespace Betty.Tests.Wallets;

public sealed class InMemoryWalletRepositoryTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(10);

    /// <summary>Starts all work at once so the requests overlap.</summary>
    private static async Task<T[]> RunConcurrentlyAsync<T>(int count, Func<int, Task<T>> work)
    {
        var start = new TaskCompletionSource();
        var tasks = Enumerable.Range(0, count)
            .Select(i => Task.Run(async () => { await start.Task; return await work(i); }))
            .ToArray();

        start.SetResult();
        return await Task.WhenAll(tasks);
    }

    private static Task<WalletMutation> Credit(WalletSnapshot wallet, decimal amount) => Task.FromResult(
        new WalletMutation(wallet with { Balance = wallet.Balance.Add(Defaults.Usdm(amount)), Version = wallet.Version + 1 },
            null,
            OperationResult.Success(wallet.Balance.Add(Defaults.Usdm(amount)))));

    [Fact]
    public async Task ConcurrentWithdrawals_CannotDoubleSpend()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);

        var results = await RunConcurrentlyAsync(20, _ => f.Service.WithdrawAsync(f.Withdraw(10m)));

        Assert.Equal(10, results.Count(r => r.IsSuccess));
        Assert.Equal(10, results.Count(r => r.Error == WalletError.InsufficientFunds));
        Assert.Equal(0m, await f.BalanceAsync());
        Assert.Equal(10, (await f.Service.GetTransactionsAsync(f.WalletId)).Count);
    }

    [Fact]
    public async Task ConcurrentBets_CannotDoubleSpend()
    {
        var game = new StubGamesApi();
        var f = await WalletFixture.CreateAsync(game, 10m);

        var results = await RunConcurrentlyAsync(20, _ => f.Service.BetAsync(f.Bet(10m)));

        Assert.Single(results, r => r.IsSuccess);
        Assert.Equal(1, game.Plays);
        Assert.Equal(0m, await f.BalanceAsync());
    }

    [Fact]
    public async Task ConcurrentDeposits_DoNotLoseUpdates()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi());

        await RunConcurrentlyAsync(50, _ => f.Service.DepositAsync(f.Deposit(2m)));

        Assert.Equal(100m, await f.BalanceAsync());
        Assert.Equal(50, (await f.Repository.GetAsync(f.WalletId)).Version);
    }

    [Fact]
    public async Task ConcurrentMixedOperations_KeepHistoryConsistentWithBalance()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(payout: 4m), 100m);

        await RunConcurrentlyAsync(60, i => (i % 3) switch
        {
            0 => f.Service.DepositAsync(f.Deposit(7m)),
            1 => f.Service.WithdrawAsync(f.Withdraw(5m)),
            _ => f.Service.BetAsync(f.Bet(3m))
        });

        var history = await f.Service.GetTransactionsAsync(f.WalletId);

        Assert.Equal(await f.BalanceAsync(), 100m + history.Sum(t => t.BalanceAfter.Amount - t.BalanceBefore.Amount));
        Assert.All(history.Zip(history.Skip(1)), p => Assert.Equal(p.First.BalanceAfter, p.Second.BalanceBefore));
    }

    [Fact]
    public async Task ConcurrentDuplicateWithdrawals_ExecuteOnce()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);
        var command = f.Withdraw(30m);

        var results = await RunConcurrentlyAsync(20, _ => f.Service.WithdrawAsync(command));

        Assert.All(results, r => { Assert.True(r.IsSuccess); Assert.Equal(70m, r.Balance.Amount); });
        Assert.Equal(70m, await f.BalanceAsync());
        Assert.Single(await f.Service.GetTransactionsAsync(f.WalletId));
    }

    [Fact]
    public async Task ConcurrentDuplicateBets_PlayTheGameOnce()
    {
        var game = new StubGamesApi(payout: 9m);
        var f = await WalletFixture.CreateAsync(game, 100m);
        var command = f.Bet(5m);

        var results = await RunConcurrentlyAsync(20, _ => f.Service.BetAsync(command));

        Assert.Equal(1, game.Plays);
        Assert.Single(results.Distinct());
        Assert.Equal(104m, await f.BalanceAsync());
    }

    [Fact]
    public async Task OperationsOnDifferentWallets_DoNotBlockEachOther()
    {
        var repo = new InMemoryWalletRepository();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        await repo.CreateAsync(a, Money.Zero("USD"));
        await repo.CreateAsync(b, Money.Zero("USD"));

        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();

        var blocked = Task.Run(() => repo.ExecuteAsync(
            new DepositCommand(Guid.NewGuid(), a, Defaults.Usdm(1m)),
            (w, _) => { entered.Set(); release.Wait(Long); return Credit(w, 1m); }));

        Assert.True(entered.Wait(Long));

        var other = repo.ExecuteAsync(new DepositCommand(Guid.NewGuid(), b, Defaults.Usdm(1m)), (w, _) => Credit(w, 1m));
        Assert.Same(other, await Task.WhenAny(other, Task.Delay(Long)));

        release.Set();
        await blocked;
    }

    [Fact]
    public async Task OperationsOnTheSameWallet_AreSerialised()
    {
        var repo = new InMemoryWalletRepository();
        var id = Guid.NewGuid();
        await repo.CreateAsync(id, Money.Zero("USD"));

        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();

        var first = Task.Run(() => repo.ExecuteAsync(
            new DepositCommand(Guid.NewGuid(), id, Defaults.Usdm(1m)),
            (w, _) => { entered.Set(); release.Wait(Long); return Credit(w, 1m); }));
        Assert.True(entered.Wait(Long));

        var second = repo.ExecuteAsync(new DepositCommand(Guid.NewGuid(), id, Defaults.Usdm(1m)), (w, _) => Credit(w, 1m));

        Assert.NotSame(second, await Task.WhenAny(second, Task.Delay(Short)));
        release.Set();
        await Task.WhenAll(first, second);
        Assert.Equal(2m, (await repo.GetAsync(id)).Balance.Amount);
    }

    [Fact]
    public async Task OperationThatThrows_LeavesStateUntouchedAndReleasesTheLock()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);
        var failing = f.Deposit(10m);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            f.Repository.ExecuteAsync(failing, (_, _) => throw new InvalidOperationException("boom")));

        Assert.Equal(100m, await f.BalanceAsync());
        Assert.Equal(0, (await f.Repository.GetAsync(f.WalletId)).Version);

        var retry = await f.Service.DepositAsync(failing).WaitAsync(Long);
        Assert.True(retry.IsSuccess);
        Assert.Equal(110m, await f.BalanceAsync());
    }

    [Fact]
    public async Task CancellationBeforeCommit_ChangesNothing()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);
        using var cts = new CancellationTokenSource();
        var command = f.Deposit(10m);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            f.Repository.ExecuteAsync(command, (w, _) => { cts.Cancel(); return Credit(w, 10m); }, cts.Token));

        Assert.Equal(100m, await f.BalanceAsync());
        Assert.Empty(await f.Repository.GetTransactionsAsync(f.WalletId));
        Assert.True((await f.Service.DepositAsync(command)).IsSuccess);
    }

    [Fact]
    public async Task CancellationWhileWaitingForTheLock_DoesNotRunTheOperation()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(), 100m);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();

        var holder = Task.Run(() => f.Repository.ExecuteAsync(
            f.Deposit(1m), (w, _) => { entered.Set(); release.Wait(Long); return Credit(w, 1m); }));
        Assert.True(entered.Wait(Long));

        using var cts = new CancellationTokenSource(Short);
        var ran = false;
        var waiter = f.Repository.ExecuteAsync(f.Deposit(5m), (w, _) => { ran = true; return Credit(w, 5m); }, cts.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter);
        release.Set();
        await holder;

        Assert.False(ran);
        Assert.Equal(101m, await f.BalanceAsync());
    }

    [Fact]
    public async Task RetryAfterCommittedOperation_ReturnsOriginalResult()
    {
        var f = await WalletFixture.CreateAsync(new StubGamesApi(payout: 20m), 100m);
        var command = f.Bet(5m);

        var original = await f.Service.BetAsync(command);
        var retried = await f.Service.BetAsync(command);

        Assert.Equal(original, retried);
        Assert.Equal(115m, await f.BalanceAsync());
    }

    [Fact]
    public async Task UnknownWallet_Throws()
    {
        var repo = new InMemoryWalletRepository();
        var missing = Guid.NewGuid();

        await Assert.ThrowsAsync<WalletNotFoundException>(() => repo.GetAsync(missing));
        await Assert.ThrowsAsync<WalletNotFoundException>(() => repo.GetTransactionsAsync(missing));
        await Assert.ThrowsAsync<WalletNotFoundException>(() =>
            repo.ExecuteAsync(new DepositCommand(Guid.NewGuid(), missing, Defaults.Usdm(1m)), (w, _) => Credit(w, 1m)));
    }

    [Fact]
    public async Task CreatingTheSameWalletTwice_Throws()
    {
        var repo = new InMemoryWalletRepository();
        var id = Guid.NewGuid();
        await repo.CreateAsync(id, Money.Zero("USD"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.CreateAsync(id, Money.Zero("USD")));
    }

    [Fact]
    public async Task IdempotencyKeys_AreScopedPerWallet()
    {
        var repo = new InMemoryWalletRepository();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        await repo.CreateAsync(a, Money.Zero("USD"));
        await repo.CreateAsync(b, Money.Zero("USD"));
        var requestId = Guid.NewGuid();

        await repo.ExecuteAsync(new DepositCommand(requestId, a, Defaults.Usdm(1m)), (w, _) => Credit(w, 1m));
        var other = await repo.ExecuteAsync(new DepositCommand(requestId, b, Defaults.Usdm(1m)), (w, _) => Credit(w, 1m));

        Assert.True(other.IsSuccess);
        Assert.Equal(1m, (await repo.GetAsync(b)).Balance.Amount);
    }
}
