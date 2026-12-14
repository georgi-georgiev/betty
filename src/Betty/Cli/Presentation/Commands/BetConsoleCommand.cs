using Betty.SharedKernel;
using Betty.Wallets.Contracts;

namespace Betty.Cli.Presentation.Commands;

public sealed class BetConsoleCommand(IWalletService service, WalletView view) : AmountCommand(view)
{
    public override string Name => "bet";

    protected override Task<OperationResult> SubmitAsync(ConsoleSession session, Money amount, CancellationToken ct) =>
        service.BetAsync(new BetCommand(Guid.NewGuid(), session.WalletId, amount, session.GameId), ct);
}
