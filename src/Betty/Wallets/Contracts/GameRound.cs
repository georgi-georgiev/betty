using Betty.SharedKernel;

namespace Betty.Wallets.Contracts;

/// <summary>
/// The Wallets context's own record of a settled game round. It copies what the Games context returned,
/// so the wallet history stays readable even if the Games contract changes.
/// </summary>
public sealed record GameRound(
    string GameId,
    int ConfigurationVersion,
    Money Bet,
    Money Payout,
    decimal Multiplier,
    string Outcome);
