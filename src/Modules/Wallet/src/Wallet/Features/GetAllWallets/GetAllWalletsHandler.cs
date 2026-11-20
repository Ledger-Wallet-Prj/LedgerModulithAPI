using BuildingBlocks.Core.Pagination;
using Marten;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.GetAllWallets;

[MartenStore(typeof(IWalletStore))]
public static class GetAllWalletsHandler
{
    public static async Task<PagedResponse<WalletListItem>> Handle(
        GetAllWalletsQuery query, IQuerySession session, CancellationToken ct)
    {
        WalletFilters filters = query.Filters ?? new WalletFilters();

        IQueryable<WalletReadModel> walletsQuery = session.Query<WalletReadModel>().AsQueryable();

        if (filters.OwnerUserId.HasValue)
            walletsQuery = walletsQuery.Where(x => x.OwnerUserId == filters.OwnerUserId.Value);

        if (filters.Status.HasValue)
            walletsQuery = walletsQuery.Where(x => x.Status == filters.Status.Value);

        if (filters.IsDefault.HasValue)
            walletsQuery = walletsQuery.Where(x => x.IsDefault == filters.IsDefault.Value);

        if (!string.IsNullOrWhiteSpace(filters.Name))
        {
            string name = filters.Name.Trim().ToLower();
            walletsQuery = walletsQuery.Where(x => x.Name.ToLower().Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(filters.Currency))
        {
            string currency = filters.Currency.Trim().ToUpper();
            walletsQuery = walletsQuery.Where(x => x.Currency == currency);
        }

        if (filters.KycLevel.HasValue)
            walletsQuery = walletsQuery.Where(x => x.KycLevel == filters.KycLevel.Value);

        if (filters.MinBalance.HasValue)
            walletsQuery = walletsQuery.Where(x => x.Balance >= filters.MinBalance.Value);

        if (filters.MaxBalance.HasValue)
            walletsQuery = walletsQuery.Where(x => x.Balance <= filters.MaxBalance.Value);

        int totalCount = await walletsQuery.CountAsync(ct);

        walletsQuery = ApplySorting(walletsQuery, query.SortOrder);

        int pageNumber = query.PageNumber;
        int pageSize = query.PageSize;

        IReadOnlyList<WalletListItem> items = await walletsQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new WalletListItem(
                x.Id,
                x.OwnerUserId,
                x.Type,
                x.Currency,
                x.Name,
                x.Status,
                x.IsDefault,
                x.KycLevel,
                x.Balance,
                x.OpenedAt))
            .ToListAsync(ct);

        return new PagedResponse<WalletListItem>(
            Items: items,
            TotalCount: totalCount,
            PageNumber: pageNumber,
            PageSize: pageSize);
    }

    private static IQueryable<WalletReadModel> ApplySorting(IQueryable<WalletReadModel> query, string? sortOrder)
    {
        return sortOrder switch
        {
            "name" => query.OrderBy(x => x.Name).ThenBy(x => x.Id),
            "name_desc" => query.OrderByDescending(x => x.Name).ThenBy(x => x.Id),

            "currency" => query.OrderBy(x => x.Currency).ThenBy(x => x.Id),
            "currency_desc" => query.OrderByDescending(x => x.Currency).ThenBy(x => x.Id),

            "balance" => query.OrderBy(x => x.Balance).ThenBy(x => x.Id),
            "balance_desc" => query.OrderByDescending(x => x.Balance).ThenBy(x => x.Id),

            "openedAt" => query.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id),
            "openedAt_desc" => query.OrderByDescending(x => x.OpenedAt).ThenBy(x => x.Id),

            _ => query.OrderByDescending(x => x.OpenedAt).ThenBy(x => x.Id)
        };
    }
}