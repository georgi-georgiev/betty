using Betty.SharedKernel;

namespace Betty.Wallets.Contracts;

public interface IWalletService
{
    /// <param name="currency">The wallet's currency, or null for the configured default.</param>
    Task<Guid> CreateWalletAsync(string? currency = null, CancellationToken ct = default);

    Task<Money> GetBalanceAsync(Guid walletId, CancellationToken ct = default);

    Task<IReadOnlyList<WalletTransaction>> GetTransactionsAsync(Guid walletId, CancellationToken ct = default);

    Task<OperationResult> DepositAsync(DepositCommand command, CancellationToken ct = default);

    Task<OperationResult> WithdrawAsync(WithdrawCommand command, CancellationToken ct = default);

    Task<OperationResult> BetAsync(BetCommand command, CancellationToken ct = default);
}
