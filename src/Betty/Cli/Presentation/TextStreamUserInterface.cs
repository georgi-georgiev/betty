namespace Betty.Cli.Presentation;

public sealed class TextStreamUserInterface(TextReader input, TextWriter output) : IUserInterface
{
    // WaitAsync lets Ctrl+C interrupt the read.
    public async Task<string?> ReadLineAsync(CancellationToken ct)
    {
        try
        {
            return await input.ReadLineAsync(ct).AsTask().WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    public Task WriteAsync(string text) => output.WriteAsync(text);

    public Task WriteLineAsync(string text) => output.WriteLineAsync(text);
}
