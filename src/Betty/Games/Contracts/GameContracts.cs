using Betty.SharedKernel;

namespace Betty.Games.Contracts;

public sealed record GameInfo(string Id);

/// <summary>Why a game refuses a stake.</summary>
public enum BetRejection
{
    None = 0,
    UnknownGame,
    UnsupportedCurrency,
    StakeOutOfLimits
}

/// <param name="RoundId">Unique per round; lets a remote Games service deduplicate retries.</param>
public sealed record PlayRoundRequest(Guid RoundId, string GameId, Money Stake);

/// <summary>Outcome of one game round.</summary>
public sealed record GameRoundResult(
    string GameId,
    int ConfigurationVersion,
    Money Stake,
    Money Payout,
    decimal Multiplier,
    string Outcome);
