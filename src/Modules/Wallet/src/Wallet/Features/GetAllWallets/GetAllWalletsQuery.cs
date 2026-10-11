using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.GetAllWallets;

public sealed record GetAllWalletsQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? OwnerUserId = null,
    Guid? OwnerMerchantId = null,
    WalletStatus? Status = null);