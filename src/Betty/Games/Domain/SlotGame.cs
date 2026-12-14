using Betty.Games.Configuration;
using Betty.Games.Contracts;
using Betty.SharedKernel;

namespace Betty.Games.Domain;

/// <summary>Validates bets and pays out what the <see cref="IPayoutStrategy"/> draws.</summary>
public sealed class SlotGame(GameOptions options, IPayoutStrategy payoutStrategy) : IGame
{
    public string Id => options.GameId;

    public BetRejection ValidateBet(Money bet)
    {
        if (!options.BetLimits.TryGetValue(bet.Currency, out var limits))
            return BetRejection.UnsupportedCurrency;

        return bet.Amount >= limits.Min && bet.Amount <= limits.Max
            ? BetRejection.None
            : BetRejection.StakeOutOfLimits;
    }

    public GameRoundResult Play(Money bet)
    {
        var rejection = ValidateBet(bet);
        if (rejection != BetRejection.None)
            throw new ArgumentOutOfRangeException(nameof(bet), $"Bet rejected: {rejection}.");

        var draw = payoutStrategy.Draw();

        var payoutAmount = decimal.Round(
            bet.Amount * draw.Multiplier, bet.DecimalPlaces, MidpointRounding.AwayFromZero);

        return new GameRoundResult(
            options.GameId,
            options.Version,
            bet,
            new Money(payoutAmount, bet.Currency, bet.DecimalPlaces),
            draw.Multiplier,
            draw.Outcome);
    }
}
