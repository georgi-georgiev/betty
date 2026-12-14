using Betty.SharedKernel;
using Betty.Wallets.Contracts;

namespace Betty.Cli.Presentation.Commands;

public sealed class DepositConsoleCommand(IWalletService service, WalletView view) : AmountCommand(view)
{
    public override string Name => "deposit";

    protected override Task<OperationResult> SubmitAsync(ConsoleSession session, Money amount, CancellationToken ct) =>
        service.DepositAsync(new DepositCommand(Guid.NewGuid(), session.WalletId, amount), ct);
}
