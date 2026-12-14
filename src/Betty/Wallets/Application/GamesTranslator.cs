using Betty.Games.Contracts;
using Betty.Wallets.Contracts;

namespace Betty.Wallets.Application;

/// <summary>
/// Anti-corruption layer: turns the Games context's language into the Wallets context's own.
/// This is the only Wallets code that reads Games types, so a change to the Games contract stops here.
/// </summary>
internal static class GamesTranslator
{
    public static WalletError ToWalletError(BetRejection rejection) => rejection switch
    {
        BetRejection.None => WalletError.None,
        BetRejection.UnknownGame => WalletError.UnknownGame,
        BetRejection.UnsupportedCurrency => WalletError.UnsupportedCurrency,
        BetRejection.StakeOutOfLimits => WalletError.InvalidBetAmount,
        _ => throw new ArgumentOutOfRangeException(nameof(rejection), rejection, "Unmapped Games rejection.")
    };

    public static GameRound ToGameRound(GameRoundResult round) =>
        new(round.GameId, round.ConfigurationVersion, round.Stake, round.Payout, round.Multiplier, round.Outcome);
}
