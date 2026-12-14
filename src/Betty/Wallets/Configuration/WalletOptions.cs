namespace Betty.Wallets.Configuration;

public sealed class WalletOptions
{
    public const string SectionName = "Wallet";

    /// <summary>Currency of wallets created without one. Must be in the shared currency catalog.</summary>
    public string DefaultCurrency { get; init; } = "USD";

    /// <summary>Maximum balance after a deposit. Winnings may exceed it.</summary>
    public decimal MaxBalance { get; init; } = 1_000_000_000m;
}
