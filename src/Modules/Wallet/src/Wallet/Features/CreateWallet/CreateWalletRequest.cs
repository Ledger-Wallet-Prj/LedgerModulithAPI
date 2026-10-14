using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.CreateWallet;

public sealed record CreateWalletRequest(
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name);