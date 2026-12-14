using System.Collections.Concurrent;
using System.Collections.Immutable;
using Betty.SharedKernel;
using Betty.Wallets.Application;
using Betty.Wallets.Contracts;
using Betty.Wallets.Domain;

namespace Betty.Wallets.Infrastructure;

/// <summary>In-memory repository. Mutations to one wallet are serialized; nothing is persisted.</summary>
public sealed class InMemoryWalletRepository : IWalletRepository
{
    private sealed record ProcessedRequest(IWalletCommand Command, OperationResult Result);

    private sealed record WalletState(
        WalletSnapshot Snapshot,
        ImmutableList<WalletTransaction> Transactions,
        ImmutableDictionary<Guid, ProcessedRequest> Requests);

    private sealed class WalletEntry(WalletState state)
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public volatile WalletState State = state;
    }

    private readonly ConcurrentDictionary<Guid, WalletEntry> _wallets = new();

    public Task CreateAsync(Guid walletId, Money initialBalance, CancellationToken ct = default)
    {
        var state = new WalletState(
            new WalletSnapshot(walletId, initialBalance, Version: 0),
            ImmutableList<WalletTransaction>.Empty,
            ImmutableDictionary<Guid, ProcessedRequest>.Empty);

        if (!_wallets.TryAdd(walletId, new WalletEntry(state)))
            throw new InvalidOperationException($"Wallet '{walletId}' already exists.");

        return Task.CompletedTask;
    }

    public Task<WalletSnapshot> GetAsync(Guid walletId, CancellationToken ct = default) =>
        Task.FromResult(GetEntry(walletId).State.Snapshot);

    public Task<IReadOnlyList<WalletTransaction>> GetTransactionsAsync(Guid walletId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<WalletTransaction>>(GetEntry(walletId).State.Transactions);

    public async Task<OperationResult> ExecuteAsync(
        IWalletCommand command,
        Func<WalletSnapshot, CancellationToken, Task<WalletMutation>> operation,
        CancellationToken ct = default)
    {
        var entry = GetEntry(command.WalletId);

        await entry.Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var current = entry.State;

            if (current.Requests.TryGetValue(command.RequestId, out var previous))
            {
                return Equals(previous.Command, command)
                    ? previous.Result
                    : OperationResult.Failure(current.Snapshot.Balance, WalletError.IdempotencyConflict);
            }

            ct.ThrowIfCancellationRequested();

            var mutation = await operation(current.Snapshot, ct).ConfigureAwait(false);

            var transactions = mutation.Transaction is null
                ? current.Transactions
                : current.Transactions.Add(mutation.Transaction);

            var next = new WalletState(
                mutation.Snapshot,
                transactions,
                current.Requests.Add(command.RequestId, new ProcessedRequest(command, mutation.Result)));

            ct.ThrowIfCancellationRequested();

            entry.State = next;

            return mutation.Result;
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    private WalletEntry GetEntry(Guid walletId) =>
        _wallets.TryGetValue(walletId, out var entry) ? entry : throw new WalletNotFoundException(walletId);
}
