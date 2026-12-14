namespace Betty.Cli.Presentation.Commands;

/// <summary>One console command.</summary>
public interface IConsoleCommand
{
    string Name { get; }

    string Usage { get; }

    /// <param name="args">The words after the command name.</param>
    Task ExecuteAsync(ConsoleSession session, string[] args, CancellationToken ct);
}
