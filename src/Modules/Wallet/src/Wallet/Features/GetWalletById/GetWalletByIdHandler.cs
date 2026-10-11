using Marten;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.GetWalletById;

[MartenStore(typeof(IWalletStore))]
public static class GetWalletByIdHandler
{
    public static async Task<GetWalletByIdResponse?> Handle(GetWalletByIdQuery query, IDocumentSession session, CancellationToken ct)
    {
        WalletReadModel? wallet = await session.LoadAsync<WalletReadModel>(query.WalletId, ct);

        if (wallet is null) return null;

        return GetWalletByIdResponse.From(wallet);
    }
}