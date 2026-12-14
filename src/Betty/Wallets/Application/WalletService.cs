using Betty.Games.Contracts;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;
using Betty.Wallets.Configuration;
using Betty.Wallets.Contracts;
using Betty.Wallets.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Betty.Wallets.Application;

/// <summary>Business rules for deposits, withdrawals and bets. A bet is one atomic mutation.</summary>
public sealed class WalletService : IWalletService
{
    private readonly IWalletRepository _repository;
    private readonly IGamesApi _games;
    private readonly WalletOptions _options;
    private readonly CurrencyCatalog _currencies;
    private readonly TimeProvider _clock;
    private readonly ILogger<WalletService> _logger;

    public WalletService(
        IWalletRepository repository,
        IGamesApi games,
        IOptions<WalletOptions> options,
        IOptions<CurrencyCatalog> currencies,
        TimeProvider clock,
        ILogger<WalletService> logger)
    {
        _repository = repository;
        _games = games;
        _options = options.Value;
        _currencies = currencies.Value;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Guid> CreateWalletAsync(string? currency = null, CancellationToken ct = default)
    {
        currency = (currency ?? _options.DefaultCurrency).ToUpperInvariant();
        var walletId = Guid.NewGuid();

        await _repository.CreateAsync(walletId, Money.Zero(currency, _currencies.DecimalPlacesFor(currency)), ct)
            .ConfigureAwait(false);

        return walletId;
    }

    public async Task<Money> GetBalanceAsync(Guid walletId, CancellationToken ct = default) =>
        (await _repository.GetAsync(walletId, ct).ConfigureAwait(false)).Balance;

    public Task<IReadOnlyList<WalletTransaction>> GetTransactionsAsync(Guid walletId, CancellationToken ct = default) =>
        _repository.GetTransactionsAsync(walletId, ct);

    public Task<OperationResult> DepositAsync(DepositCommand command, CancellationToken ct = default) =>
        ExecuteAsync(command, TransactionType.Deposit, (wallet, _) =>
        {
            if (Validate(wallet, command.Amount) is { } error)
                return Reject(wallet, error);

            if (command.Amount.Amount > _options.MaxBalance - wallet.Balance.Amount)
                return Reject(wallet, WalletError.BalanceLimitExceeded);

            var balance = wallet.Balance.Add(command.Amount);
            return Commit(wallet, command, TransactionType.Deposit, balance, payout: null, game: null);
        }, ct);

    public Task<OperationResult> WithdrawAsync(WithdrawCommand command, CancellationToken ct = default) =>
        ExecuteAsync(command, TransactionType.Withdrawal, (wallet, _) =>
        {
            if (Validate(wallet, command.Amount) is { } error)
                return Reject(wallet, error);

            if (command.Amount.Amount > wallet.Balance.Amount)
                return Reject(wallet, WalletError.InsufficientFunds);

            var balance = wallet.Balance.Subtract(command.Amount);

            return Commit(wallet, command, TransactionType.Withdrawal, balance, payout: null, game: null);
        }, ct);

    public Task<OperationResult> BetAsync(BetCommand command, CancellationToken ct = default) =>
        ExecuteAsync(command, TransactionType.BetSettlement, async (wallet, token) =>
        {
            if (Validate(wallet, command.Amount) is { } error)
                return await Reject(wallet, error).ConfigureAwait(false);

            var rejection = await _games.ValidateBetAsync(command.GameId, command.Amount, token).ConfigureAwait(false);
            if (rejection != BetRejection.None)
                return await Reject(wallet, GamesTranslator.ToWalletError(rejection)).ConfigureAwait(false);

            if (command.Amount.Amount > wallet.Balance.Amount)
                return await Reject(wallet, WalletError.InsufficientFunds).ConfigureAwait(false);

            // The request ID doubles as the round ID, so a remote Games service can deduplicate retries.
            var round = await _games
                .PlayRoundAsync(new PlayRoundRequest(command.RequestId, command.GameId, command.Amount), token)
                .ConfigureAwait(false);
            var game = GamesTranslator.ToGameRound(round);

            var balance = wallet.Balance.Subtract(command.Amount).Add(game.Payout);

            return await Commit(wallet, command, TransactionType.BetSettlement, balance, game.Payout, game)
                .ConfigureAwait(false);
        }, ct);

    private async Task<OperationResult> ExecuteAsync(
        IWalletCommand command,
        TransactionType type,
        Func<WalletSnapshot, CancellationToken, Task<WalletMutation>> operation,
        CancellationToken ct)
    {
        var result = await _repository.ExecuteAsync(command, operation, ct).ConfigureAwait(false);

        if (result.IsSuccess)
            _logger.LogInformation(
                "{Type} {Amount} on wallet {WalletId} (request {RequestId}) -> balance {Balance}",
                type, command.Amount, command.WalletId, command.RequestId, result.Balance);
        else
            _logger.LogInformation(
                "{Type} {Amount} on wallet {WalletId} (request {RequestId}) rejected: {Error}",
                type, command.Amount, command.WalletId, command.RequestId, result.Error);

        return result;
    }

    /// <summary>Amount must match the wallet's currency and be positive.</summary>
    private static WalletError? Validate(WalletSnapshot wallet, Money amount)
    {
        if (!amount.IsCompatibleWith(wallet.Balance))
            return WalletError.CurrencyMismatch;

        return amount.Amount > 0 ? null : WalletError.InvalidAmount;
    }

    private static Task<WalletMutation> Reject(WalletSnapshot wallet, WalletError error) =>
        Task.FromResult(new WalletMutation(wallet, Transaction: null, OperationResult.Failure(wallet.Balance, error)));

    private Task<WalletMutation> Commit(
        WalletSnapshot wallet,
        IWalletCommand command,
        TransactionType type,
        Money newBalance,
        Money? payout,
        GameRound? game)
    {
        var transaction = new WalletTransaction(
            Guid.NewGuid(),
            command.RequestId,
            wallet.Id,
            type,
            command.Amount,
            payout,
            wallet.Balance,
            newBalance,
            _clock.GetUtcNow(),
            game);

        return Task.FromResult(new WalletMutation(
            wallet with { Balance = newBalance, Version = wallet.Version + 1 },
            transaction,
            OperationResult.Success(newBalance, game)));
    }
}
