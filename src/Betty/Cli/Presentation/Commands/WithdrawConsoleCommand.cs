using Betty.SharedKernel;
using Betty.Wallets.Contracts;

namespace Betty.Cli.Presentation.Commands;

public sealed class WithdrawConsoleCommand(IWalletService service, WalletView view) : AmountCommand(view)
{
    public override string Name => "withdraw";

    protected override Task<OperationResult> SubmitAsync(ConsoleSession session, Money amount, CancellationToken ct) =>
        service.WithdrawAsync(new WithdrawCommand(Guid.NewGuid(), session.WalletId, amount), ct);
}
