using Betty.SharedKernel;

namespace Betty.Wallets.Contracts;

public sealed record OperationResult(
    bool IsSuccess,
    Money Balance,
    WalletError Error = WalletError.None,
    GameRound? Game = null)
{
    public static OperationResult Success(Money balance, GameRound? game = null) =>
        new(true, balance, WalletError.None, game);

    public static OperationResult Failure(Money balance, WalletError error) =>
        new(false, balance, error);
}
