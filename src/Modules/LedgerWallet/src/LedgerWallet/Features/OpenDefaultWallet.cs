using System.Security.Cryptography;
using System.Text;
using Marten;
using Marten.Exceptions;
using Microsoft.Extensions.Logging;
using BuildingBlocks.Core.Events.IntegrationEvents;
using LedgerWallet.LedgerWallet.Models.Write;

namespace LedgerWallet.LedgerWallet.Features;

// Opens the first wallet for a newly created user and marks it as the default one.
public static class OpenDefaultWalletHandler
{
    public static Task Handle(
        CustomerCreated @eventCustomerCreated, IWalletStore store, ILogger<OpenDefaultWalletMarker> logger, CancellationToken ct) =>
        Open(store, logger, ownerUserId: @eventCustomerCreated.CustomerId, WalletType.Personal, "Personal Wallet", @eventCustomerCreated.OccurredAt, ct);

    public static Task Handle(
        MerchantCreated @eventMerchantCreated, IWalletStore store, ILogger<OpenDefaultWalletMarker> logger, CancellationToken ct) =>
        Open(store, logger, ownerUserId: @eventMerchantCreated.MerchantId, WalletType.Business, "Business Wallet", @eventMerchantCreated.OccurredAt, ct);

    private static async Task Open(
        IWalletStore store,
        ILogger<OpenDefaultWalletMarker> logger,
        Guid ownerUserId,
        WalletType type,
        string name,
        DateTimeOffset openedAt,
        CancellationToken ct)
    {
        // Deterministic stream id: a redelivered "created" event maps to the same stream,
        // so it can never produce a second default wallet.
        Guid walletId = DefaultWalletId(ownerUserId, type);

        WalletOpened opened = new(
            WalletId: walletId,
            OwnerUserId: ownerUserId,
            Type: type,
            Currency: WalletCurrency.NPR,
            Name: name,
            IsDefault: true,
            Balance: 0,
            OpenedAt: openedAt);

        await using IDocumentSession session = store.LightweightSession();
        session.Events.StartStream(walletId, opened);

        try
        {
            await session.SaveChangesAsync(ct);   // inline projection builds WalletReadModel in the same transaction
            logger.LogInformation("Opened default {Type} wallet {WalletId} for user {UserId}", type, walletId, ownerUserId);
        }
        catch (ExistingStreamIdCollisionException)
        {
            logger.LogInformation("Default wallet {WalletId} for user {UserId} already exists, skipping", walletId, ownerUserId);
        }
    }

    private static Guid DefaultWalletId(Guid ownerUserId, WalletType type)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes($"default-wallet:{type}:{ownerUserId:N}"));
        return new Guid(hash);
    }
}

public sealed class OpenDefaultWalletMarker;