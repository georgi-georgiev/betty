namespace Betty.Wallets.Contracts;

/// <summary>Expected business failures.</summary>
public enum WalletError
{
    None = 0,
    InvalidAmount,
    InsufficientFunds,
    InvalidBetAmount,
    CurrencyMismatch,
    UnsupportedCurrency,
    UnknownGame,
    BalanceLimitExceeded,
    IdempotencyConflict
}
