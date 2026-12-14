using Betty.SharedKernel;

namespace Betty.Wallets.Contracts;

/// <summary>Record of one committed operation. Amounts are positive; <see cref="Type"/> gives the direction.</summary>
public sealed record WalletTransaction(
    Guid Id,
    Guid RequestId,
    Guid WalletId,
    TransactionType Type,
    Money Amount,
    Money? Payout,
    Money BalanceBefore,
    Money BalanceAfter,
    DateTimeOffset CreatedAt,
    GameRound? Game = null);
