using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersRequest(
    int PageNumber = 1,
    int PageSize = 20,
    string? SortOrder = null,
    string? Subject = null,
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

public sealed record GetAllCustomersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SortOrder = null,
    CustomerFilters? Filters = null) : IPageRequest<CustomerFilters>;

public sealed record CustomerFilters(
    string? Subject = null,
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
    string Subject,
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
                [AsParameters] GetAllCustomersRequest request, IMessageBus bus, CancellationToken ct) =>
            {
                CustomerFilters filters = new(
                    Subject: request.Subject,
                    Email: request.Email,
                    PhoneNumber: request.PhoneNumber,
                    FirstName: request.FirstName,
                    LastName: request.LastName,
                    Street: request.Street,
                    Locality: request.Locality,
                    Region: request.Region,
                    PostalCode: request.PostalCode,
                    Country: request.Country,
                    Status: request.Status,
                    MinRewardPoints: request.MinRewardPoints,
                    MaxRewardPoints: request.MaxRewardPoints);

                GetAllCustomersQuery query = new(
                    PageNumber: request.PageNumber,
                    PageSize: request.PageSize,
                    SortOrder: request.SortOrder,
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