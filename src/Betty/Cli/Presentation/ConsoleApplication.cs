using Betty.Cli.Presentation.Commands;
using Betty.Games.Contracts;
using Betty.Wallets.Contracts;

namespace Betty.Cli.Presentation;

/// <summary>Reads lines and runs the matching <see cref="IConsoleCommand"/>.</summary>
public sealed class ConsoleApplication
{
    private readonly IWalletService _wallets;
    private readonly IGamesApi _games;
    private readonly IUserInterface _ui;
    private readonly WalletView _view;
    private readonly IConsoleCommand[] _commands;
    private readonly Dictionary<string, IConsoleCommand> _byName;

    public ConsoleApplication(
        IWalletService wallets,
        IGamesApi games,
        IUserInterface ui,
        WalletView view,
        IEnumerable<IConsoleCommand> commands)
    {
        _wallets = wallets;
        _games = games;
        _ui = ui;
        _view = view;
        _commands = commands.ToArray();
        _byName = _commands.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        // The Wallets context picks the default currency; the opening balance tells us which one it chose.
        var walletId = await _wallets.CreateWalletAsync(ct: ct);
        var opening = await _wallets.GetBalanceAsync(walletId, ct);
        var defaultGame = await _games.GetDefaultGameAsync(ct);
        var session = new ConsoleSession(walletId, opening.Currency, opening.DecimalPlaces, defaultGame.Id);

        await _view.ShowWelcomeAsync(walletId, _commands.Select(c => c.Usage), ct);

        while (!session.IsFinished && !ct.IsCancellationRequested)
        {
            await _ui.WriteAsync("> ");

            var line = await _ui.ReadLineAsync(ct);
            if (line is null)
                break;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
                continue;

            if (_byName.TryGetValue(parts[0], out var command))
                await command.ExecuteAsync(session, parts[1..], ct);
            else
                await _view.ShowMessageAsync("Unknown command.", walletId, ct);
        }

        await _view.ShowFarewellAsync(walletId);
    }
}
