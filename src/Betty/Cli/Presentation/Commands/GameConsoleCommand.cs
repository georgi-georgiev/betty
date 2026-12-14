using Betty.Games.Contracts;

namespace Betty.Cli.Presentation.Commands;

/// <summary>Chooses the game for later bets.</summary>
public sealed class GameConsoleCommand(IGamesApi games, WalletView view) : IConsoleCommand
{
    public string Name => "game";

    public string Usage => "game <id>";

    public async Task ExecuteAsync(ConsoleSession session, string[] args, CancellationToken ct)
    {
        if (args.Length != 1)
        {
            await view.ShowMessageAsync($"Usage: {Usage}", session.WalletId, ct);
            return;
        }

        if (await games.FindGameAsync(args[0], ct) is not { } game)
        {
            await view.ShowMessageAsync("Unknown game.", session.WalletId, ct);
            return;
        }

        session.GameId = game.Id;
        await view.ShowMessageAsync($"Game set to {game.Id}.", session.WalletId, ct);
    }
}
