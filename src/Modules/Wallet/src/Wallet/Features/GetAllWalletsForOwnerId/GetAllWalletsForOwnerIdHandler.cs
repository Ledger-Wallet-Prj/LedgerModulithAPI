using Marten;
using Wallet.Wallet.Features.GetAllWallets;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.GetAllWalletsForOwnerId;

[MartenStore(typeof(IWalletStore))]
public static class GetAllWalletsForOwnerIdHandler
{
    public static async Task<GetAllWalletsResponse> Handle(
        GetAllWalletsForOwnerIdRequest request, 
        IQuerySession session,
        CancellationToken ct)
    {
        int page = Math.Max(1, request.Page);
        int pageSize = Math.Clamp(request.PageSize, 1, 100);

        IQueryable<WalletReadModel> walletsQuery = session.Query<WalletReadModel>()
            .Where(x => x.OwnerUserId == request.OwnerUserId);

        int totalCount = await walletsQuery.CountAsync(ct);

        IReadOnlyList<WalletReadModel> wallets = await walletsQuery
            .OrderByDescending(x => x.OpenedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new GetAllWalletsResponse(
            Items: wallets.Select(WalletListItem.From).ToList(),
            Page: page,
            PageSize: pageSize,
            TotalCount: totalCount);
    }
}