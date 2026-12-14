using Betty.SharedKernel;
using Betty.Wallets.Contracts;

namespace Betty.Cli.Presentation;

/// <summary>Everything the player reads.</summary>
public sealed class WalletView(IUserInterface ui, IWalletService service, MoneyFormatter formatter)
{
    public async Task ShowWelcomeAsync(Guid walletId, IEnumerable<string> usages, CancellationToken ct)
    {
        await ui.WriteLineAsync("Welcome to Betty!");
        await ShowBalanceAsync(walletId, ct);
        await ui.WriteLineAsync($"Commands: {string.Join(", ", usages)}");
    }

    public async Task ShowFarewellAsync(Guid walletId)
    {
        var final = await service.GetBalanceAsync(walletId, CancellationToken.None);
        await ui.WriteLineAsync($"Goodbye! Final balance: {formatter.Format(final)}");
        await ui.WriteLineAsync("Good luck and hope to speak to you soon!");
    }

    public async Task ShowBalanceAsync(Guid walletId, CancellationToken ct) =>
        await ui.WriteLineAsync($"Balance: {formatter.Format(await service.GetBalanceAsync(walletId, ct))}");

    public async Task ShowMessageAsync(string message, Guid walletId, CancellationToken ct)
    {
        await ui.WriteLineAsync(message);
        await ShowBalanceAsync(walletId, ct);
    }

    public async Task ShowResultAsync(OperationResult result, int decimals)
    {
        if (!result.IsSuccess)
        {
            await ui.WriteLineAsync(Describe(result.Error, decimals));
        }
        else if (result.Game is { } game)
        {
            var net = game.Payout.Amount - game.Bet.Amount;
            await ui.WriteLineAsync(game.Payout.IsZero
                ? $"You lost {formatter.Format(game.Bet)}."
                : $"{game.Outcome}! Payout {formatter.Format(game.Payout)} (x{game.Multiplier:0.##}), " +
                  $"net {(net >= 0 ? "+" : "-")}{formatter.Format(new Money(Math.Abs(net), game.Bet.Currency, game.Bet.DecimalPlaces))}.");
        }
        else
        {
            await ui.WriteLineAsync("Operation successful.");
        }

        await ui.WriteLineAsync($"Balance: {formatter.Format(result.Balance)}");
    }

    public static string Describe(WalletError error, int decimals) => error switch
    {
        WalletError.InvalidAmount => $"Amount must be positive with at most {decimals} decimal places.",
        WalletError.InsufficientFunds => "Insufficient funds.",
        WalletError.InvalidBetAmount => "Bet is outside the allowed limits for this game.",
        WalletError.BalanceLimitExceeded => "This deposit would put the balance above the deposit limit.",
        WalletError.UnsupportedCurrency => "This currency is not supported by the game.",
        WalletError.CurrencyMismatch => "Currency does not match the wallet.",
        WalletError.UnknownGame => "Unknown game.",
        WalletError.IdempotencyConflict => "Request id was already used for a different operation.",
        _ => "Operation failed."
    };
}
