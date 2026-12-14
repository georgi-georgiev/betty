namespace Betty.Cli.Presentation.Commands;

/// <summary>State shared by the commands of one run.</summary>
public sealed class ConsoleSession(Guid walletId, string currency, int decimalPlaces, string gameId)
{
    public Guid WalletId { get; } = walletId;
    public string Currency { get; } = currency;
    public int DecimalPlaces { get; } = decimalPlaces;
    public string GameId { get; set; } = gameId;
    public bool IsFinished { get; private set; }

    public void Finish() => IsFinished = true;
}
