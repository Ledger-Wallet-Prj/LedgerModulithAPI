using BuildingBlocks.Core.Result;
using Identity.Data;
using Identity.Identity.Features.Shared.Errors;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Merchants.GetMerchantById;

[Storage(typeof(IdentityContext))]
public static class GetMerchantByIdHandler
{
    public static async Task<Result<GetMerchantByIdResponse>> Handle(
        GetMerchantByIdQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        GetMerchantByIdResponse? merchant = await db.Merchants
            .AsNoTracking()
            .Where(x => x.Id == query.MerchantId)
            .Select(x => new GetMerchantByIdResponse(
                x.Id,
                x.FirstName,
                x.LastName,
                x.Email,
                x.EmailVerified,
                x.PhoneNumber,
                x.PhoneNumberConfirmed,
                x.Address,
                x.CompanyName,
                x.PanNumber,
                x.BusinessType,
                x.Status,
                x.CreatedAt))
            .FirstOrDefaultAsync(ct);

        if (merchant is null)
            return Result.Failure<GetMerchantByIdResponse>(IdentityErrors.MerchantNotFound);

        return Result.Success(merchant);
    }
}