using BuildingBlocks.Core.Pagination;
using Identity.Data;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

[Storage(typeof(IdentityContext))]
public static class GetAllCustomersHandler
{
    public static async Task<PagedResponse<CustomerListItem>> Handle(
        GetAllCustomersQuery query, IdentityContext db, CancellationToken ct)
    {
        CustomerFilters filters = query.Filters ?? new CustomerFilters();

        IQueryable<Customer> customersQuery = db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filters.Subject))
            customersQuery = customersQuery.Where(x => x.KeycloakSubject == filters.Subject);
        
        // Email
        if (!string.IsNullOrWhiteSpace(filters.Email))
        {
            string pattern = CreateContainsPattern(filters.Email);
            customersQuery = customersQuery.Where(x => EF.Functions.ILike(x.Email, pattern, "\\"));
        }

        // Phone
        if (!string.IsNullOrWhiteSpace(filters.PhoneNumber))
        {
            string pattern = CreateContainsPattern(filters.PhoneNumber);
            customersQuery = customersQuery.Where(x => EF.Functions.ILike(x.PhoneNumber, pattern, "\\"));
        }

        // First name
        if (!string.IsNullOrWhiteSpace(filters.FirstName))
        {
            string pattern = CreateContainsPattern(filters.FirstName);
            customersQuery = customersQuery.Where(x => EF.Functions.ILike(x.FirstName, pattern, "\\"));
        }

        // Last name
        if (!string.IsNullOrWhiteSpace(filters.LastName))
        {
            string pattern = CreateContainsPattern(filters.LastName);
            customersQuery = customersQuery.Where(x => EF.Functions.ILike(x.LastName, pattern, "\\"));
        }

        // Street
        if (!string.IsNullOrWhiteSpace(filters.Street))
        {
            string pattern = CreateContainsPattern(filters.Street);
            customersQuery = customersQuery.Where(x =>
                x.Address != null &&
                x.Address.Street != null &&
                EF.Functions.ILike(x.Address.Street, pattern, "\\"));
        }

        // Locality
        if (!string.IsNullOrWhiteSpace(filters.Locality))
        {
            string pattern = CreateContainsPattern(filters.Locality);
            customersQuery = customersQuery.Where(x =>
                x.Address != null &&
                x.Address.Locality != null &&
                EF.Functions.ILike(x.Address.Locality, pattern, "\\"));
        }

        // /Region
        if (!string.IsNullOrWhiteSpace(filters.Region))
        {
            string pattern = CreateContainsPattern(filters.Region);
            customersQuery = customersQuery.Where(x =>
                x.Address != null &&
                x.Address.Region != null &&
                EF.Functions.ILike(x.Address.Region, pattern, "\\"));
        }

        // Postal code
        if (!string.IsNullOrWhiteSpace(filters.PostalCode))
        {
            string pattern = CreateContainsPattern(filters.PostalCode);
            customersQuery = customersQuery.Where(x =>
                x.Address != null &&
                x.Address.PostalCode != null &&
                EF.Functions.ILike(x.Address.PostalCode, pattern, "\\"));
        }

        // Country
        if (!string.IsNullOrWhiteSpace(filters.Country))
        {
            string pattern = CreateContainsPattern(filters.Country);
            customersQuery = customersQuery.Where(x =>
                x.Address != null &&
                x.Address.Country != null &&
                EF.Functions.ILike(x.Address.Country, pattern, "\\"));
        }

        // Status
        if (filters.Status.HasValue)
            customersQuery = customersQuery.Where(x => x.Status == filters.Status.Value);

        // Reward points
        if (filters.MinRewardPoints.HasValue)
            customersQuery = customersQuery.Where(x => x.RewardPoints >= filters.MinRewardPoints.Value);

        if (filters.MaxRewardPoints.HasValue)
            customersQuery = customersQuery.Where(x => x.RewardPoints <= filters.MaxRewardPoints.Value);

        int totalCount = await customersQuery.CountAsync(ct);

        customersQuery = ApplySorting(customersQuery, query.SortOrder);

        List<CustomerListItem> items = await customersQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new CustomerListItem(
                x.Id,
                x.KeycloakSubject,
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
            .ToListAsync(ct);

        return new PagedResponse<CustomerListItem>(
            Items: items,
            TotalCount: totalCount,
            PageNumber: query.PageNumber,
            PageSize: query.PageSize);
    }

    private static IQueryable<Customer> ApplySorting(IQueryable<Customer> query, string? sortOrder)
    {
        return sortOrder switch
        {
            "firstName" => query.OrderBy(x => x.FirstName).ThenBy(x => x.Id),
            "firstName_desc" => query.OrderByDescending(x => x.FirstName).ThenBy(x => x.Id),
            
            "lastName" => query.OrderBy(x => x.LastName).ThenBy(x => x.Id),
            "lastName_desc" => query.OrderByDescending(x => x.LastName).ThenBy(x => x.Id),
            
            "email" => query.OrderBy(x => x.Email).ThenBy(x => x.Id),
            "email_desc" => query.OrderByDescending(x => x.Email).ThenBy(x => x.Id),
            
            "rewardPoints" => query.OrderBy(x => x.RewardPoints).ThenBy(x => x.Id),
            "rewardPoints_desc" => query.OrderByDescending(x => x.RewardPoints).ThenBy(x => x.Id),
            
            "createdAt" => query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),
            "createdAt_desc" => query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id),
            
            _ => query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
        };
    }

    private static string CreateContainsPattern(string value)
    {
        string escaped = value.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return $"%{escaped}%";
    }
}