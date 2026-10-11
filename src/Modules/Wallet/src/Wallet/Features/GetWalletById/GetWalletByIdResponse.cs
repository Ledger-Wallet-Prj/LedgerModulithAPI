using Wallet.Wallet.Models.Read;
using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.GetWalletById;

public sealed record GetWalletByIdResponse(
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
    public static GetWalletByIdResponse From(WalletReadModel wallet)
    {
        return new GetWalletByIdResponse(
            Id: wallet.Id,
            OwnerUserId: wallet.OwnerUserId,
            OwnerMerchantId: wallet.OwnerMerchantId,
            Type: wallet.Type,
            Currency: wallet.Currency,
            Name: wallet.Name,
            Status: wallet.Status,
            IsDefault: wallet.IsDefault,
            KycLevel: wallet.KycLevel,
            Balance: wallet.Balance,
            OpenedAt: wallet.OpenedAt);
    }
}