using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SortOrder = null,
    CustomerFilters? Filters = null) : IPageRequest<CustomerFilters>;

public sealed record CustomerFilters(
    string? Email = null,
    string? PhoneNumber = null,
    string? FirstName = null,
    string? LastName = null,
    string? Street = null,
    string? Locality = null,
    string? Region = null,
    string? PostalCode = null,
    string? Country = null,
    CustomerStatus? Status = null,
    decimal? MinRewardPoints = null,
    decimal? MaxRewardPoints = null);

public sealed record CustomerListItem(
    Guid CustomerId,
    string FirstName,
    string LastName,
    string Email,
    bool EmailVerified,
    string PhoneNumber,
    bool PhoneNumberConfirmed,
    UserAddress? Address,
    CustomerStatus Status,
    decimal RewardPoints,
    DateTimeOffset CreatedAt);

public sealed class GetAllCustomersEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/customers", async (
                int? pageNumber,
                int? pageSize,
                string? sortOrder,
                string? email,
                string? phoneNumber,
                string? firstName,
                string? lastName,
                string? street,
                string? locality,
                string? region,
                string? postalCode,
                string? country,
                CustomerStatus? status,
                decimal? minRewardPoints,
                decimal? maxRewardPoints,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                CustomerFilters filters = new(
                    Email: email,
                    PhoneNumber: phoneNumber,
                    FirstName: firstName,
                    LastName: lastName,
                    Street: street,
                    Locality: locality,
                    Region: region,
                    PostalCode: postalCode,
                    Country: country,
                    Status: status,
                    MinRewardPoints: minRewardPoints,
                    MaxRewardPoints: maxRewardPoints);

                GetAllCustomersQuery query = new(
                    PageNumber: pageNumber ?? 1,
                    PageSize: pageSize ?? 20,
                    SortOrder: sortOrder,
                    Filters: filters);

                PagedResponse<CustomerListItem> response =
                    await bus.InvokeAsync<PagedResponse<CustomerListItem>>(query, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllCustomers")
            .WithSummary("Get customers with pagination, filtering and sorting")
            .WithDescription("""
                             Retrieves a paginated list of customers.

                             Supports filtering by email, phone number, first name, last name, locality, region, postal code, customer status, and reward points.
                             Supports sorting by first name, last name, email, reward points, and creation date.

                             Default sorting: createdAt_desc.
                             """)
            .Produces<PagedResponse<CustomerListItem>>()
            .ProducesValidationProblem();

        return builder;
    }
}