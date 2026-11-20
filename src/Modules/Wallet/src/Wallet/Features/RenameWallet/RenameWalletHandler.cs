using BuildingBlocks.Core.Result;
using Marten;
using Wallet.Wallet.Models.Write;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.RenameWallet;

[MartenStore(typeof(IWalletStore))]
public static class RenameWalletHandler
{
    public static async Task<Result<RenameWalletResponse>> Handle(
        RenameWalletCommand command,
        IDocumentSession session,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        WalletRenamed walletRenamed = new(WalletId: command.WalletId, NewName: command.NewName);

        session.Events.Append(command.WalletId, walletRenamed);

        await session.SaveChangesAsync(ct);

        RenameWalletResponse response = new(WalletId: command.WalletId, Name: command.NewName);

        return Result.Success(response);
    }
}