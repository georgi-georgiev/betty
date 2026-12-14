using Betty.Games.Application;
using Betty.Games.Contracts;
using Betty.Games.Domain;

namespace Betty.Tests.Games;

/// <summary>The public contract other contexts depend on.</summary>
public sealed class GamesApiTests
{
    private static GamesApi Create(params IGame[] games) => new(new GameRegistry(games));

    [Fact]
    public async Task DefaultGame_IsTheFirstRegistered()
    {
        var api = Create(new StubGame(gameId: "Alpha"), new StubGame(gameId: "Beta"));

        Assert.Equal(new GameInfo("Alpha"), await api.GetDefaultGameAsync());
    }

    [Fact]
    public async Task FindGame_ReturnsCanonicalId_OrNull()
    {
        var api = Create(new StubGame(gameId: "Alpha"));

        Assert.Equal("Alpha", (await api.FindGameAsync("ALPHA"))!.Id);
        Assert.Null(await api.FindGameAsync("Beta"));
    }

    [Fact]
    public async Task ValidateBet_ReportsUnknownGamesAndGameRules()
    {
        var api = Create(new StubGame());

        Assert.Equal(BetRejection.UnknownGame, await api.ValidateBetAsync("Roulette", Defaults.Usdm(5m)));
        Assert.Equal(BetRejection.StakeOutOfLimits, await api.ValidateBetAsync("ClassicSlot", Defaults.Usdm(11m)));
        Assert.Equal(BetRejection.None, await api.ValidateBetAsync("ClassicSlot", Defaults.Usdm(5m)));
    }

    [Fact]
    public async Task PlayRound_PlaysTheRequestedGame()
    {
        var game = new StubGame(payout: 7m);
        var api = Create(game);

        var result = await api.PlayRoundAsync(new PlayRoundRequest(Guid.NewGuid(), "classicslot", Defaults.Usdm(5m)));

        Assert.Equal(7m, result.Payout.Amount);
        Assert.Equal(1, game.Plays);
    }

    [Fact]
    public async Task PlayRound_OnUnknownGame_Throws()
    {
        var api = Create(new StubGame());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            api.PlayRoundAsync(new PlayRoundRequest(Guid.NewGuid(), "Roulette", Defaults.Usdm(5m))));
    }
}
