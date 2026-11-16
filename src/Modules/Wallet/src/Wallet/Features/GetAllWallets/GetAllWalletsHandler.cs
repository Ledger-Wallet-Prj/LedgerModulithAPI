using Marten;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.GetAllWallets;

[MartenStore(typeof(IWalletStore))]
public static class GetAllWalletsHandler
{
    public static async Task<GetAllWalletsResponse> Handle(
        GetAllWalletsRequest request,
        IQuerySession session,
        CancellationToken ct)
    {
        int page = Math.Max(1, request.Page);
        int pageSize = Math.Clamp(request.PageSize, 1, 100);

        IQueryable<WalletReadModel> walletsQuery = session.Query<WalletReadModel>().AsQueryable();

        if (request.OwnerUserId.HasValue)
            walletsQuery = walletsQuery.Where(x => x.OwnerUserId == request.OwnerUserId.Value);

        if (request.OwnerMerchantId.HasValue)
            walletsQuery = walletsQuery.Where(x => x.OwnerMerchantId == request.OwnerMerchantId.Value);

        if (request.Status.HasValue)
            walletsQuery = walletsQuery.Where(x => x.Status == request.Status.Value);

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