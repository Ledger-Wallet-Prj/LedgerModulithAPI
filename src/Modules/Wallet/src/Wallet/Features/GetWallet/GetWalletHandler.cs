using Marten;
using Wallet.Wallet.Models.Read;

namespace Wallet.Wallet.Features.GetWallet;

public sealed record GetWalletRequest(Guid WalletId);

public static class GetWalletHandler
{
    public static async Task<WalletReadModel?> Handle(
        GetWalletRequest query,
        IQuerySession session,
        CancellationToken cancellationToken) 
    {
        return await session.LoadAsync<WalletReadModel>(query.WalletId, cancellationToken);
    }
}