using BuildingBlocks.Core.Result;
using Identity.Data;
using Identity.Identity.Features.Shared.Errors;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Merchants.GetMyMerchant;

[Storage(typeof(IdentityContext))]
public static class GetMyMerchantHandler
{
    public static async Task<Result<GetMyMerchantResponse>> Handle(
        GetMyMerchantQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        GetMyMerchantResponse? merchant = await db.Merchants
            .AsNoTracking()
            .Where(x => x.KeycloakSubject == query.KeycloakSubject)
            .Select(x => new GetMyMerchantResponse(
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
            return Result.Failure<GetMyMerchantResponse>(IdentityErrors.MerchantNotFound);

        return Result.Success(merchant);
    }
}