using BuildingBlocks.Core.Result;
using Identity.Data;
using Identity.Identity.Features.Shared.Errors;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Customers.GetCustomerById;

[Storage(typeof(IdentityContext))]
public static class GetCustomerByIdHandler
{
    public static async Task<Result<GetCustomerByIdResponse>> Handle(
        GetCustomerByIdQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        GetCustomerByIdResponse? customer = await db.Customers
            .AsNoTracking()
            .Where(x => x.Id == query.CustomerId)
            .Select(x => new GetCustomerByIdResponse(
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
            return Result.Failure<GetCustomerByIdResponse>(IdentityErrors.CustomerNotFound);

        return Result.Success(customer);
    }
}