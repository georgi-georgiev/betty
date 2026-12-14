using Betty.SharedKernel;

namespace Betty.Wallets.Contracts;

/// <summary>A request to change a wallet. <see cref="RequestId"/> is the idempotency key.</summary>
public interface IWalletCommand
{
    Guid RequestId { get; }
    Guid WalletId { get; }
    Money Amount { get; }
}

public sealed record DepositCommand(Guid RequestId, Guid WalletId, Money Amount) : IWalletCommand;

public sealed record WithdrawCommand(Guid RequestId, Guid WalletId, Money Amount) : IWalletCommand;

public sealed record BetCommand(Guid RequestId, Guid WalletId, Money Amount, string GameId) : IWalletCommand;
