using Betty.SharedKernel;
using Betty.Wallets.Contracts;

namespace Betty.Wallets.Domain;

/// <summary>A wallet at a point in time. <see cref="Version"/> increases with every change.</summary>
public sealed record WalletSnapshot(Guid Id, Money Balance, long Version);

/// <summary>The proposed result of an operation, applied only when the repository commits it.</summary>
public sealed record WalletMutation(
    WalletSnapshot Snapshot,
    WalletTransaction? Transaction,
    OperationResult Result);
