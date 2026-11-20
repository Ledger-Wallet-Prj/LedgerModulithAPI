using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wallet.Wallet.Models.Write;
using Wolverine;

namespace Wallet.Wallet.Features.GetAllWallets;

public sealed record GetAllWalletsRequest(
    int PageNumber = 1,
    int PageSize = 20,
    string? SortOrder = null,
    Guid? OwnerUserId = null,
    WalletStatus? Status = null,
    bool? IsDefault = null,
    string? Name = null,
    string? Currency = null,
    int? KycLevel = null,
    decimal? MinBalance = null,
    decimal? MaxBalance = null);

public sealed record GetAllWalletsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SortOrder = null,
    WalletFilters? Filters = null) : IPageRequest<WalletFilters>;

public sealed record WalletFilters(
    Guid? OwnerUserId = null,
    WalletStatus? Status = null,
    bool? IsDefault = null,
    string? Name = null,
    string? Currency = null,
    int? KycLevel = null,
    decimal? MinBalance = null,
    decimal? MaxBalance = null);

public sealed record WalletListItem(
    Guid Id,
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name,
    WalletStatus Status,
    bool IsDefault,
    int KycLevel,
    long Balance,
    DateTimeOffset OpenedAt);

public sealed class GetAllWalletsEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        WalletRouteGroup.Map(builder).MapGet("/", async (
                [AsParameters] GetAllWalletsRequest request, IMessageBus bus, CancellationToken ct) =>
            {
                WalletFilters filters = new(
                    OwnerUserId: request.OwnerUserId,
                    Status: request.Status,
                    IsDefault: request.IsDefault,
                    Name: request.Name,
                    Currency: request.Currency,
                    KycLevel: request.KycLevel,
                    MinBalance: request.MinBalance,
                    MaxBalance: request.MaxBalance);

                GetAllWalletsQuery query = new(
                    PageNumber: request.PageNumber,
                    PageSize: request.PageSize,
                    SortOrder: request.SortOrder,
                    Filters: filters);

                PagedResponse<WalletListItem> response =
                    await bus.InvokeAsync<PagedResponse<WalletListItem>>(query, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllWallets")
            .WithSummary("Get wallets with pagination, filtering and sorting")
            .WithDescription("""
                             Retrieves a paginated list of wallets.

                             Supports filtering by owner user ID, wallet status, default wallet, wallet name, currency, KYC level, and minimum/maximum balance.
                             Supports sorting by name, currency, balance, and opening date.

                             Default sorting: openedAt_desc.
                             """)
            .Produces<PagedResponse<WalletListItem>>()
            .ProducesValidationProblem();


        return builder;
    }
}