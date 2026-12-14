using Betty.Games.Contracts;
using Betty.SharedKernel;

namespace Betty.Games.Domain;

public interface IGame
{
    string Id { get; }

    /// <summary>Returns the reason a bet is not acceptable, or <see cref="BetRejection.None"/>.</summary>
    BetRejection ValidateBet(Money bet);

    /// <summary>Plays one round and returns the outcome. Does not touch the wallet.</summary>
    GameRoundResult Play(Money bet);
}
