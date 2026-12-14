using System.Globalization;
using Betty.SharedKernel;
using Betty.Wallets.Contracts;

namespace Betty.Cli.Presentation.Commands;

/// <summary>Base for commands of the form <c>name &lt;amount&gt;</c>.</summary>
public abstract class AmountCommand(WalletView view) : IConsoleCommand
{
    public abstract string Name { get; }

    public string Usage => $"{Name} <amount>";

    protected abstract Task<OperationResult> SubmitAsync(ConsoleSession session, Money amount, CancellationToken ct);

    public async Task ExecuteAsync(ConsoleSession session, string[] args, CancellationToken ct)
    {
        if (args.Length != 1 ||
            !decimal.TryParse(
                args[0],
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var raw))
        {
            await view.ShowMessageAsync($"Usage: {Usage}", session.WalletId, ct);
            return;
        }

        // Parsing can round long inputs, so check the original digits.
        var decimalPoint = args[0].IndexOf('.');
        var hasExcessPrecision = decimalPoint >= 0 &&
            args[0].AsSpan(decimalPoint + 1).TrimEnd('0').Length > session.DecimalPlaces;
        if (hasExcessPrecision || !Money.TryCreate(raw, session.Currency, session.DecimalPlaces, out var amount))
        {
            await view.ShowMessageAsync(
                WalletView.Describe(WalletError.InvalidAmount, session.DecimalPlaces), session.WalletId, ct);
            return;
        }

        var result = await SubmitAsync(session, amount!, ct);
        await view.ShowResultAsync(result, session.DecimalPlaces);
    }
}
