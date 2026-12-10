using JasperFx.Events;
using LedgerWallet.LedgerWallet.Models.Read;
using LedgerWallet.LedgerWallet.Models.Write;
using Marten.Events.Aggregation;

namespace LedgerWallet.LedgerWallet.Models.Projections;

public sealed class WalletReadModelProjection : SingleStreamProjection<WalletReadModel, Guid>
{
    public static WalletReadModel Create(IEvent<WalletOpened> @walletOpened) => new()
    {
        Id = @walletOpened.Data.WalletId,
        OwnerUserId = @walletOpened.Data.OwnerUserId,
        Type = @walletOpened.Data.Type,
        Currency = @walletOpened.Data.Currency,
        Name = @walletOpened.Data.Name,
        IsDefault = @walletOpened.Data.IsDefault,
        Balance = @walletOpened.Data.Balance,
        Status = WalletStatus.Active,
        OpenedAt = @walletOpened.Data.OpenedAt
    };

    public static void Apply(WalletRenamed @walletRenamed, WalletReadModel model) =>
        model.Name = @walletRenamed.NewName;

    public static void Apply(WalletSetAsDefault _, WalletReadModel model) => model.IsDefault = true;
    
    public static void Apply(WalletCredited @walletCredited, WalletReadModel model) =>
        model.Balance = model.Balance += @walletCredited.Amount;

    public static void Apply(WalletDebited @walletDebited, WalletReadModel model) =>
        model.Balance = model.Balance -= @walletDebited.Amount;

    public static void Apply(WalletDebitRefunded @walletDebitRefunded, WalletReadModel model) =>
        model.Balance += @walletDebitRefunded.Amount;

    public static void Apply(WalletFrozen _, WalletReadModel model) => model.Status = WalletStatus.Frozen;
    public static void Apply(WalletUnfrozen _, WalletReadModel model) => model.Status = WalletStatus.Active;
    public static void Apply(WalletClosed _, WalletReadModel model) => model.Status = WalletStatus.Closed;

    public static void Apply(WalletLimitPolicyChanged @limitPolicyChanged, WalletReadModel model) =>
        model.KycLevel = @limitPolicyChanged.KycLevel;
}