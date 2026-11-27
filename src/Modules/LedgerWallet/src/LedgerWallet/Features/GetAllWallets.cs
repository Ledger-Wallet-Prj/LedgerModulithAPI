using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Security;
using LedgerWallet.LedgerWallet.Models.Read;
using Marten;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;

namespace LedgerWallet.LedgerWallet.Features;

public static class GetWalletsEndpoint
{
    public sealed record WalletListResponse(
        IReadOnlyList<WalletReadModel> Items,
        int Page,
        int PageSize,
        long TotalCount);

    private const int MaxPageSize = 100;

    public static ProblemDetails Validate(int page, int pageSize)
    {
        if (page < 1) return Problem("page must be 1 or greater.");
        if (pageSize is < 1 or > MaxPageSize) return Problem($"pageSize must be between 1 and {MaxPageSize}.");

        return WolverineContinue.NoProblems;
    }

    [Authorize(Policy = AppPolicies.Authenticated)]
    [MartenStore(typeof(IWalletStore))]
    [WolverineGet("")]
    [ProducesResponseType(typeof(WalletListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public static async Task<WalletListResponse> Get(
        ICurrentUserProvider currentUser,
        IQuerySession session,
        CancellationToken ct,
        int page = 1,
        int pageSize = 20)
    {
        Guid? ownerUserId = await currentUser.GetCurrentUserIdAsync(ct);

        IQueryable<WalletReadModel> query = session.Query<WalletReadModel>()
            .Where(w => w.OwnerUserId == ownerUserId);

        long total = await query.LongCountAsync(ct);

        IReadOnlyList<WalletReadModel> items = await query
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.OpenedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new WalletListResponse(items, page, pageSize, total);
    }

    private static ProblemDetails Problem(string detail) => new()
    {
        Title = "Invalid paging parameters",
        Detail = detail,
        Status = StatusCodes.Status400BadRequest
    };
}