using BuildingBlocks.Core.Result;
using Identity.Data;
using Identity.Identity.Features.Shared.Errors;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Customers.GetMyCustomer;

[Storage(typeof(IdentityContext))]
public static class GetMyCustomerHandler
{
    public static async Task<Result<GetMyCustomerResponse>> Handle(
        GetMyCustomerQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        GetMyCustomerResponse? customer = await db.Customers
            .AsNoTracking()
            .Where(x => x.KeycloakSubject == query.KeycloakSubject)
            .Select(x => new GetMyCustomerResponse(
                x.Id,
                x.FirstName,
                x.LastName,
                x.Email,
                x.EmailVerified,
                x.PhoneNumber,
                x.PhoneNumberConfirmed,
                x.Address,
                x.Status,
                x.RewardPoints,
                x.CreatedAt))
            .FirstOrDefaultAsync(ct);

        if (customer is null)
            return Result.Failure<GetMyCustomerResponse>(IdentityErrors.CustomerNotFound);

        return Result.Success(customer);
    }
}