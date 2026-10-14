using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.CreateWallet;

public sealed record CreateWalletCommand(
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name);