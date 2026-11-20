using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Merchants.GetAllMerchants;

public sealed record GetAllMerchantsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SortOrder = null,
    MerchantFilters? Filters = null) : IPageRequest<MerchantFilters>;

public sealed record MerchantFilters(
    string? Subject = null,
    string? Email = null,
    string? PhoneNumber = null,
    string? FirstName = null,
    string? LastName = null,
    string? CompanyName = null,
    string? PanNumber = null,
    string? Street = null,
    string? Locality = null,
    string? Region = null,
    string? PostalCode = null,
    string? Country = null,
    MerchantStatus? Status = null,
    BusinessType? BusinessType = null);

public sealed record MerchantListItem(
    Guid MerchantId,
    string Subject,
    string FirstName,
    string LastName,
    string Email,
    bool EmailVerified,
    string PhoneNumber,
    bool PhoneNumberConfirmed,
    UserAddress? Address,
    string CompanyName,
    string PanNumber,
    BusinessType BusinessType,
    MerchantStatus Status,
    DateTimeOffset CreatedAt);

public sealed class GetAllMerchantsEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/merchants", async (
                int? pageNumber,
                int? pageSize,
                string? sortOrder,
                string? subject,
                string? email,
                string? phoneNumber,
                string? firstName,
                string? lastName,
                string? companyName,
                string? panNumber,
                string? street,
                string? locality,
                string? region,
                string? postalCode,
                string? country,
                MerchantStatus? status,
                BusinessType? businessType,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                MerchantFilters filters = new(
                    Subject: subject,
                    Email: email,
                    PhoneNumber: phoneNumber,
                    FirstName: firstName,
                    LastName: lastName,
                    CompanyName: companyName,
                    PanNumber: panNumber,
                    Street: street,
                    Locality: locality,
                    Region: region,
                    PostalCode: postalCode,
                    Country: country,
                    Status: status,
                    BusinessType: businessType);

                GetAllMerchantsQuery query = new(
                    PageNumber: pageNumber ?? 1,
                    PageSize: pageSize ?? 20,
                    SortOrder: sortOrder,
                    Filters: filters);

                PagedResponse<MerchantListItem> response =
                    await bus.InvokeAsync<PagedResponse<MerchantListItem>>(query, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllMerchants")
            .WithSummary("Get merchants with pagination, filtering and sorting")
            .WithDescription("""
                             Retrieves a paginated list of merchants.

                             Supports filtering by email, phone number, first name, last name, company name, PAN number, address, merchant status, and business type.

                             Supports sorting by first name, last name, email, company name, creation date, and status. 

                             Default sorting: createdAt_desc.
                             """)
            .Produces<PagedResponse<MerchantListItem>>()
            .ProducesValidationProblem();

        return builder;
    }
}