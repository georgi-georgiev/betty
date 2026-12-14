using Betty.Games.Domain;

namespace Betty.Tests.Games;

public sealed class GameRegistryTests
{
    [Fact]
    public void FindsGamesByIdIgnoringCase()
    {
        var registry = new GameRegistry([new StubGame(gameId: "Alpha")]);

        Assert.True(registry.TryGet("ALPHA", out var game));
        Assert.Equal("Alpha", game.Id);
    }

    [Fact]
    public void UnknownId_IsNotFound()
    {
        var registry = new GameRegistry([new StubGame(gameId: "Alpha")]);

        Assert.False(registry.TryGet("Beta", out _));
    }

    [Fact]
    public void DefaultId_IsTheFirstRegisteredGame()
    {
        var registry = new GameRegistry([new StubGame(gameId: "Alpha"), new StubGame(gameId: "Beta")]);

        Assert.Equal("Alpha", registry.DefaultId);
    }

    [Fact]
    public void EmptyRegistry_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => new GameRegistry([]));
    }
}
