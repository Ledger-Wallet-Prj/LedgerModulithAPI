using BuildingBlocks.Core.Result;
using Identity.Data;
using Identity.Identity.Features.Customers.GetCustomerById;
using Identity.Identity.Features.Shared.Errors;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Customers.GetMyCustomer;

[Storage(typeof(IdentityContext))]
public static class GetMyCustomerHandler
{
    public static async Task<Result<GetCustomerByIdResponse>> Handle(
        GetMyCustomerQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        GetCustomerByIdResponse? customer = await db.Customers
            .AsNoTracking()
            .Where(x => x.KeycloakSubject == query.KeycloakSubject)
            .Select(x => new GetCustomerByIdResponse(
                x.Id,
                x.FirstName,
                x.LastName,
                x.Email,
                x.EmailConfirmed,
                x.PhoneNumber,
                x.PhoneNumberConfirmed,
                x.Address,
                x.Status,
                x.CreatedAt))
            .FirstOrDefaultAsync(ct);

        return customer is null
            ? Result.Failure<GetCustomerByIdResponse>(IdentityErrors.CustomerNotFound)
            : Result.Success(customer);
    }
}