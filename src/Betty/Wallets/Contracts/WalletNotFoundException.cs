namespace Betty.Wallets.Contracts;

public sealed class WalletNotFoundException(Guid walletId)
    : Exception($"Wallet '{walletId}' does not exist.");
