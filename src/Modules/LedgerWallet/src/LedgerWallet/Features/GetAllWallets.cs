using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using Marten;
using Wolverine.Http;
using Wolverine.Marten;
using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Core.Security;
using LedgerWallet.LedgerWallet.Models.Read;
using LedgerWallet.LedgerWallet.Models.Write;

namespace LedgerWallet.LedgerWallet.Features;

public sealed record WalletFilters(
    WalletStatus? Status = null,
    string? Name = null,
    string? Currency = null,
    int? KycLevel = null,
    decimal? MinBalance = null,
    decimal? MaxBalance = null);

public sealed record GetAllWalletsQuery(
    int? PageNumber = null,
    int? PageSize = null,
    string? SortOrder = null,
    WalletStatus? Status = null,
    string? Name = null,
    string? Currency = null,
    int? KycLevel = null,
    decimal? MinBalance = null,
    decimal? MaxBalance = null);

public static class GetWalletsEndpoint
{
    private const int DefaultPageNumber = 1;
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int MaxPageNumber = 1_000_000;
    
    private static readonly string[] AllowedCurrencies = ["NPR", "EUR", "USD"];

    [Tags("Wallets")]
    [EndpointSummary("Get all wallets")]
    [EndpointDescription("""
                         Retrieves a paginated list of wallets belonging to the authenticated user.

                         Features:
                         - Pagination using PageNumber and PageSize.
                         - Sorting by name, currency, balance, and opened date.
                         - Filtering by wallet status, name, currency, KYC level, and balance range.
                         - Results are automatically scoped to the authenticated user.

                         Default pagination:
                         - PageNumber: 1
                         - PageSize: 20
                         - Maximum PageSize: 100

                         Default sorting: OpenedAt descending.
                         """)]
    [Authorize(Policy = AppPolicies.Authenticated)]
    [MartenStore(typeof(IWalletStore))]
    [WolverineGet("")]
    [ProducesResponseType(typeof(PagedResponse<WalletReadModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public static async Task<PagedResponse<WalletReadModel>> Get(
        [FromQuery] GetAllWalletsQuery query,
        ICurrentUserProvider currentUser,
        IQuerySession session,
        CancellationToken ct)
    {
        Guid ownerUserId = await currentUser.GetCurrentUserIdAsync(ct) ??
                           throw new UnauthorizedAccessException("User not authorized.");
        
        int pageNumber = Math.Clamp(query.PageNumber ?? DefaultPageNumber, 1, MaxPageNumber);
        int pageSize = Math.Clamp(query.PageSize ?? DefaultPageSize, 1, MaxPageSize);
        
        WalletFilters filters = new(
            query.Status,
            query.Name,
            query.Currency,
            query.KycLevel,
            query.MinBalance,
            query.MaxBalance);

        IQueryable<WalletReadModel> filtered = ApplyFilters(
            session.Query<WalletReadModel>().Where(w => w.OwnerUserId == ownerUserId), filters);

        int totalCount = await filtered.CountAsync(ct);

        IReadOnlyList<WalletReadModel> items = await ApplySorting(filtered, query.SortOrder)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResponse<WalletReadModel>(items, totalCount, pageNumber, pageSize);
    }

    public sealed class GetAllWalletsValidator : AbstractValidator<GetAllWalletsQuery>
    {
        private static readonly string[] AllowedSortOrders =
        [
            "name", "name_desc",
            "currency", "currency_desc",
            "balance", "balance_desc",
            "openedAt", "openedAt_desc"
        ];

        public GetAllWalletsValidator()
        {
            RuleFor(x => x.PageNumber).InclusiveBetween(1, MaxPageNumber)
                .When(x => x.PageNumber.HasValue);
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize)
                .When(x => x.PageSize.HasValue);
            
            RuleFor(x => x.SortOrder)
                .Must(sortOrder =>
                    sortOrder is null || AllowedSortOrders.Contains(sortOrder.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage($"sortOrder must be one of: {string.Join(", ", AllowedSortOrders)}.");

            RuleFor(x => x.Status)
                .Must(status => !status.HasValue || Enum.IsDefined(typeof(WalletStatus), status.Value))
                .WithMessage("Invalid wallet status.");

            RuleFor(x => x.Currency)
                .Must(currency => currency is null || AllowedCurrencies.Contains(currency.Trim().ToUpper()))
                .WithMessage($"Currency must be one of: {string.Join(", ", AllowedCurrencies)}.");
            
            RuleFor(x => x.KycLevel).GreaterThanOrEqualTo(0)
                .When(x => x.KycLevel.HasValue);

            RuleFor(x => x.MinBalance).GreaterThanOrEqualTo(0)
                .When(x => x.MinBalance.HasValue);

            RuleFor(x => x.MaxBalance).GreaterThanOrEqualTo(0)
                .When(x => x.MaxBalance.HasValue);

            RuleFor(x => x)
                .Must(query => !query.MinBalance.HasValue || !query.MaxBalance.HasValue ||
                               query.MinBalance <= query.MaxBalance)
                .WithMessage("Minimum balance cannot exceed maximum balance.");
        }
    }

    private static IQueryable<WalletReadModel> ApplyFilters(IQueryable<WalletReadModel> query, WalletFilters? filters)
    {
        if (filters is null) return query;

        if (filters.Status.HasValue)
            query = query.Where(x => x.Status == filters.Status.Value);
        
        if (!string.IsNullOrWhiteSpace(filters.Name))
        {
            string name = filters.Name.Trim().ToLowerInvariant();
            query = query.Where(x => x.Name.ToLower().Contains(name));
        }
        
        if (!string.IsNullOrWhiteSpace(filters.Currency))
        {
            string currency = filters.Currency.Trim().ToUpperInvariant();
            query = query.Where(x => x.Currency == currency);
        }
        
        if (filters.KycLevel.HasValue)
            query = query.Where(x => x.KycLevel == filters.KycLevel.Value);

        if (filters.MinBalance.HasValue)
            query = query.Where(x => x.Balance >= filters.MinBalance.Value);

        if (filters.MaxBalance.HasValue)
            query = query.Where(x => x.Balance <= filters.MaxBalance.Value);

        return query;
    }

    private static IOrderedQueryable<WalletReadModel>
        ApplySorting(IQueryable<WalletReadModel> query, string? sortOrder) =>
        sortOrder?.Trim().ToLowerInvariant() switch
        {
            "name" => query.OrderBy(x => x.Name).ThenBy(x => x.Id),
            "name_desc" => query.OrderByDescending(x => x.Name).ThenBy(x => x.Id),

            "currency" => query.OrderBy(x => x.Currency).ThenBy(x => x.Id),
            "currency_desc" => query.OrderByDescending(x => x.Currency).ThenBy(x => x.Id),

            "balance" => query.OrderBy(x => x.Balance).ThenBy(x => x.Id),
            "balance_desc" => query.OrderByDescending(x => x.Balance).ThenBy(x => x.Id),

            "openedat" => query.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id),
            "openedat_desc" => query.OrderByDescending(x => x.OpenedAt).ThenBy(x => x.Id),

            _ => query.OrderByDescending(x => x.OpenedAt).ThenBy(x => x.Id)
        };
}