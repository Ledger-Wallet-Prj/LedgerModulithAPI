using BuildingBlocks.Core.Result;

namespace Wallet.Wallet.Features.Shared.Errors;

/// <summary>
/// Errors that can occur while working with wallets.
/// </summary>
internal static class WalletErrors
{
    /// <summary>
    /// The requested wallet does not exist.
    /// </summary>
    public static readonly Error NotFound =
        new("Wallet.NotFound", "Wallet not found.", ErrorType.NotFound);

    /// <summary>
    /// The requested wallet owner does not exist.
    /// </summary>
    public static readonly Error OwnerNotFound =
        new("Wallet.OwnerNotFound", "Wallet owner not found.", ErrorType.NotFound);
    
    /// <summary>
    /// The wallet name is empty.
    /// </summary>
    public static readonly Error NameRequired =
        new("Wallet.NameRequired", "Wallet name is required.", ErrorType.Validation);

    /// <summary>
    /// The wallet is inactive and cannot accept operations.
    /// </summary>
    public static readonly Error Inactive =
        new("Wallet.Inactive", "Wallet is inactive.", ErrorType.Conflict);

    /// <summary>
    /// The wallet is closed and cannot accept operations.
    /// </summary>
    public static readonly Error Closed = 
        new("Wallet.Closed", "A closed wallet cannot be modified.");

    /// <summary>
    /// The wallet is not renamable.
    /// </summary>
    public static readonly Error NotRenamable =
        new("Wallet.NotRenamable", "This wallet type cannot be renamed.");
        
    /// <summary>
    /// The amount of a deposit, withdrawal or transfer is zero or negative.
    /// </summary>
    public static readonly Error InvalidAmount =
        new("Wallet.InvalidAmount", "Amount must be greater than zero.", ErrorType.Validation);

    /// <summary>
    /// The source and destination of a transfer are the same wallet.
    /// </summary>
    public static readonly Error SameWalletTransfer =
        new("Wallet.SameWalletTransfer", "Cannot transfer funds to the same wallet.", ErrorType.Validation);

    /// <summary>
    /// Another wallet already uses the requested name.
    /// </summary>
    /// <param name="walletName">The name that is already taken.</param>
    public static Error NameAlreadyTaken(string walletName) =>
        new("Wallet.NameAlreadyTaken", $"Wallet name already taken: {walletName}.", ErrorType.Conflict);

    /// <summary>
    /// Wallet already exists.
    /// </summary>
    public static Error WalletAlreadyExists =>
        new("Wallet.AlreadyExists", "Wallet already exists.", ErrorType.Conflict);
    
    /// <summary>
    /// The wallet balance is lower than the amount requested.
    /// </summary>
    /// <param name="balance">The current wallet balance.</param>
    /// <param name="amount">The requested amount.</param>
    public static Error InsufficientFunds(decimal balance, decimal amount) =>
        new("Wallet.InsufficientFunds", $"Insufficient funds: balance is {balance}, requested {amount}.");

    /// <summary>
    /// The currency of an operation differs from the wallet currency.
    /// </summary>
    /// <param name="expected">The wallet currency.</param>
    /// <param name="actual">The currency supplied by the operation.</param>
    public static Error CurrencyMismatch(string expected, string actual) =>
        new("Wallet.CurrencyMismatch",
            $"Currency mismatch: wallet uses {expected}, but {actual} was provided.",
            ErrorType.Validation);
}