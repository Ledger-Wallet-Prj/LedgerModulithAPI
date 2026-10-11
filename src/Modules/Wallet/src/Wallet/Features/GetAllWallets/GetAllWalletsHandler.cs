using Marten;
using Marten.Linq;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.GetAllWallets;

[MartenStore(typeof(IWalletStore))]
public static class GetAllWalletsHandler
{
    public static async Task<GetAllWalletsResponse> Handle(
        GetAllWalletsQuery query,
        IQuerySession session,
        CancellationToken ct)
    {
        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, 100);

        IQueryable<WalletReadModel> walletsQuery = session.Query<WalletReadModel>().AsQueryable();

        if (query.OwnerUserId.HasValue)
            walletsQuery = walletsQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);

        if (query.OwnerMerchantId.HasValue)
            walletsQuery = walletsQuery.Where(x => x.OwnerMerchantId == query.OwnerMerchantId.Value);

        if (query.Status.HasValue)
            walletsQuery = walletsQuery.Where(x => x.Status == query.Status.Value);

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