using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.CreateWallet;

public sealed record CreateWalletResponse(
    Guid WalletId,
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name,
    WalletStatus Status,
    bool IsDefault,
    DateTimeOffset OpenedAt);