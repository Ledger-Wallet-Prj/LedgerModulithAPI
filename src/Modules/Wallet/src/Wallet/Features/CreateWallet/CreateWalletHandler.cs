using BuildingBlocks.Core.Result;
using JasperFx.Events;
using Marten;
using Microsoft.Extensions.Logging;
using Wallet.Wallet.Features.Shared.Errors;
using Wallet.Wallet.Models.Write;
using Wolverine.Marten;
using WalletAggregate = Wallet.Wallet.Models.Write.Wallet;

namespace Wallet.Wallet.Features.CreateWallet;

[MartenStore(typeof(IWalletStore))]
public static class CreateWalletHandler
{
    public static async Task<Result<CreateWalletResponse>> Handle(
        CreateWalletCommand command,
        IDocumentSession session,
        ILogger logger,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        Guid walletId = Guid.CreateVersion7();
        DateTimeOffset openedAt = DateTimeOffset.UtcNow;

        StreamState? existing = await session.Events.FetchStreamStateAsync(walletId, ct);

        if (existing is not null)
            Result.Failure<CreateWalletResponse>(WalletErrors.WalletAlreadyExists);

        WalletOpened walletOpened = new(
            WalletId: walletId,
            OwnerUserId: command.OwnerUserId,
            Type: command.Type,
            Currency: command.Currency,
            Name: command.Name,
            IsDefault: false,
            OpenedAt: openedAt);

        session.Events.StartStream<WalletAggregate>(walletId, walletOpened);

        await session.SaveChangesAsync(ct);
        
        CreateWalletResponse response = new(
            WalletId: walletId,
            OwnerUserId: command.OwnerUserId,
            Type: command.Type,
            Currency: command.Currency,
            Name: command.Name,
            Status: WalletStatus.Active,
            IsDefault: false,
            OpenedAt: openedAt);

        logger.LogInformation("Opening wallet {WalletId} for owner {OwnerUserId}", walletId, command.OwnerUserId);

        return Result.Success(response);
    }
}