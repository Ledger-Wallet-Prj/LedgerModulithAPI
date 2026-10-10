using JasperFx.Events;
using Marten.Events.Aggregation;
using Wallet.Wallet.Models.Read;
using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Models.Projections;

public sealed class WalletReadModelProjection : SingleStreamProjection<WalletReadModel, Guid>
{
    public static WalletReadModel Create(IEvent<WalletOpened> @walletOpened) => new()
    {
        Id = @walletOpened.Data.WalletId,
        OwnerUserId = @walletOpened.Data.OwnerUserId,
        OwnerMerchantId = @walletOpened.Data.OwnerMerchantId,
        Type = @walletOpened.Data.Type,
        Currency = @walletOpened.Data.Currency,
        Name = @walletOpened.Data.Name,
        IsDefault = @walletOpened.Data.IsDefault,
        Status = WalletStatus.Active,
        OpenedAt = @walletOpened.Data.OpenedAt
    };

    public static void Apply(WalletRenamed @walletRenamed, WalletReadModel model) => model.Name = @walletRenamed.NewName;

    public static void Apply(WalletSetAsDefault _, WalletReadModel model) => model.IsDefault = true;
    

    public static void Apply(WalletCredited @walletCredited, WalletReadModel m) => m.Balance = @walletCredited.BalanceAfter;
    public static void Apply(WalletDebited @walletDebited, WalletReadModel m) => m.Balance = @walletDebited.BalanceAfter;
    

    public static void Apply(WalletFrozen _, WalletReadModel model) => model.Status = WalletStatus.Frozen;
    public static void Apply(WalletUnfrozen _, WalletReadModel model) => model.Status = WalletStatus.Active;
    public static void Apply(WalletClosed _, WalletReadModel model) => model.Status = WalletStatus.Closed;
    public static void Apply(WalletLimitPolicyChanged @limitPolicyChanged, WalletReadModel model) => model.KycLevel = @limitPolicyChanged.KycLevel;
    
}