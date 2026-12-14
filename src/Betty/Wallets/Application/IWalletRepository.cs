using Betty.SharedKernel;
using Betty.Wallets.Contracts;
using Betty.Wallets.Domain;

namespace Betty.Wallets.Application;

/// <summary>Wallet storage. <see cref="ExecuteAsync"/> applies one change atomically.</summary>
public interface IWalletRepository
{
    /// <exception cref="InvalidOperationException">The wallet already exists.</exception>
    Task CreateAsync(Guid walletId, Money initialBalance, CancellationToken ct = default);

    /// <exception cref="WalletNotFoundException"/>
    Task<WalletSnapshot> GetAsync(Guid walletId, CancellationToken ct = default);

    /// <summary>
    /// Runs <paramref name="operation"/> with exclusive access to the wallet. A repeated request ID returns the
    /// stored result, or <see cref="WalletError.IdempotencyConflict"/> if the command differs.
    /// Nothing is saved if the operation throws. The operation is async so it can call other services
    /// (such as Games) while holding the wallet.
    /// </summary>
    /// <exception cref="WalletNotFoundException"/>
    Task<OperationResult> ExecuteAsync(
        IWalletCommand command,
        Func<WalletSnapshot, CancellationToken, Task<WalletMutation>> operation,
        CancellationToken ct = default);

    /// <exception cref="WalletNotFoundException"/>
    Task<IReadOnlyList<WalletTransaction>> GetTransactionsAsync(Guid walletId, CancellationToken ct = default);
}
