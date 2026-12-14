namespace Betty.Cli.Presentation.Commands;

public sealed class ExitConsoleCommand(WalletView view) : IConsoleCommand
{
    public string Name => "exit";

    public string Usage => "exit";

    public Task ExecuteAsync(ConsoleSession session, string[] args, CancellationToken ct)
    {
        if (args.Length > 0)
            return view.ShowMessageAsync($"Usage: {Usage}", session.WalletId, ct);

        session.Finish();
        return Task.CompletedTask;
    }
}
