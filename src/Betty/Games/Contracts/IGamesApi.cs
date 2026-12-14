using Betty.SharedKernel;

namespace Betty.Games.Contracts;

/// <summary>
/// Public surface of the Games context. Async and DTO-only so that, once Games runs as its own service,
/// an HTTP or gRPC client can implement it without changing callers.
/// </summary>
public interface IGamesApi
{
    /// <summary>The game used until another is chosen.</summary>
    Task<GameInfo> GetDefaultGameAsync(CancellationToken ct = default);

    /// <summary>Looks a game up by ID, ignoring case. Returns null when it does not exist.</summary>
    Task<GameInfo?> FindGameAsync(string gameId, CancellationToken ct = default);

    /// <summary>Checks a stake against the game's rules without playing.</summary>
    Task<BetRejection> ValidateBetAsync(string gameId, Money stake, CancellationToken ct = default);

    /// <summary>Plays one round. Does not touch any wallet.</summary>
    /// <exception cref="ArgumentException">The game does not exist or rejects the stake.</exception>
    Task<GameRoundResult> PlayRoundAsync(PlayRoundRequest request, CancellationToken ct = default);
}
