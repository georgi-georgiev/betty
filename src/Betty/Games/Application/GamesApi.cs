using Betty.Games.Contracts;
using Betty.Games.Domain;
using Betty.SharedKernel;

namespace Betty.Games.Application;

/// <summary>In-process implementation of <see cref="IGamesApi"/> over the registered games.</summary>
public sealed class GamesApi(IGameRegistry registry) : IGamesApi
{
    public Task<GameInfo> GetDefaultGameAsync(CancellationToken ct = default) =>
        Task.FromResult(new GameInfo(registry.DefaultId));

    public Task<GameInfo?> FindGameAsync(string gameId, CancellationToken ct = default) =>
        Task.FromResult(registry.TryGet(gameId, out var game) ? new GameInfo(game.Id) : null);

    public Task<BetRejection> ValidateBetAsync(string gameId, Money stake, CancellationToken ct = default) =>
        Task.FromResult(registry.TryGet(gameId, out var game) ? game.ValidateBet(stake) : BetRejection.UnknownGame);

    public Task<GameRoundResult> PlayRoundAsync(PlayRoundRequest request, CancellationToken ct = default)
    {
        if (!registry.TryGet(request.GameId, out var game))
            throw new ArgumentException($"Game '{request.GameId}' does not exist.", nameof(request));

        ct.ThrowIfCancellationRequested();
        return Task.FromResult(game.Play(request.Stake));
    }
}
