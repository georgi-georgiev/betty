namespace Betty.Cli.Presentation;

/// <summary>Text input and output.</summary>
public interface IUserInterface
{
    /// <summary>Returns null when input ends or is cancelled.</summary>
    Task<string?> ReadLineAsync(CancellationToken ct);

    Task WriteAsync(string text);

    Task WriteLineAsync(string text);
}
