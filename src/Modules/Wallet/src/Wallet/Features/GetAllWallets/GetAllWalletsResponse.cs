using Wallet.Wallet.Models.Read;
using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.GetAllWallets;

public sealed record WalletListItem(
    Guid Id,
    Guid OwnerUserId,
    Guid? OwnerMerchantId,
    WalletType Type,
    string Currency,
    string Name,
    WalletStatus Status,
    bool IsDefault,
    int KycLevel,
    long Balance,
    DateTimeOffset OpenedAt)
{
    public static WalletListItem From(WalletReadModel wallet) =>
        new(
            wallet.Id,
            wallet.OwnerUserId,
            wallet.OwnerMerchantId,
            wallet.Type,
            wallet.Currency,
            wallet.Name,
            wallet.Status,
            wallet.IsDefault,
            wallet.KycLevel,
            wallet.Balance,
            wallet.OpenedAt);
}

public sealed record GetAllWalletsResponse(IReadOnlyList<WalletListItem> Items, int Page, int PageSize, int TotalCount);