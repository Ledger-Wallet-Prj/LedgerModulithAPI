using BuildingBlocks.Core.Pagination;
using Identity.Data;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace Identity.Identity.Features.Merchants.GetAllMerchants;

[Storage(typeof(IdentityContext))]
public static class GetAllMerchantsHandler
{
    public static async Task<PagedResponse<MerchantListItem>> Handle(
        GetAllMerchantsQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        MerchantFilters filters = query.Filters ?? new MerchantFilters();

        IQueryable<Merchant> merchantsQuery = db.Merchants.AsNoTracking();
        
        if (!string.IsNullOrWhiteSpace(filters.Subject))
            merchantsQuery = merchantsQuery.Where(x => x.KeycloakSubject == filters.Subject);
        
        if (!string.IsNullOrWhiteSpace(filters.Email))
        {
            string pattern = CreateContainsPattern(filters.Email);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.Email, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.Email))
        {
            string pattern = CreateContainsPattern(filters.Email);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.Email, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.PhoneNumber))
        {
            string pattern = CreateContainsPattern(filters.PhoneNumber);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.PhoneNumber, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.FirstName))
        {
            string pattern = CreateContainsPattern(filters.FirstName);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.FirstName, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.LastName))
        {
            string pattern = CreateContainsPattern(filters.LastName);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.LastName, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.CompanyName))
        {
            string pattern = CreateContainsPattern(filters.CompanyName);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.CompanyName, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.PanNumber))
        {
            string pattern = CreateContainsPattern(filters.PanNumber);
            merchantsQuery = merchantsQuery.Where(x => EF.Functions.ILike(x.PanNumber, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.Street))
        {
            string pattern = CreateContainsPattern(filters.Street);
            merchantsQuery = merchantsQuery.Where(x =>
                x.Address != null &&
                x.Address.Street != null &&
                EF.Functions.ILike(x.Address.Street, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.Locality))
        {
            string pattern = CreateContainsPattern(filters.Locality);
            merchantsQuery = merchantsQuery.Where(x =>
                x.Address != null &&
                x.Address.Locality != null &&
                EF.Functions.ILike(x.Address.Locality, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.Region))
        {
            string pattern = CreateContainsPattern(filters.Region);
            merchantsQuery = merchantsQuery.Where(x =>
                x.Address != null &&
                x.Address.Region != null &&
                EF.Functions.ILike(x.Address.Region, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.PostalCode))
        {
            string pattern = CreateContainsPattern(filters.PostalCode);
            merchantsQuery = merchantsQuery.Where(x =>
                x.Address != null &&
                x.Address.PostalCode != null &&
                EF.Functions.ILike(x.Address.PostalCode, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filters.Country))
        {
            string pattern = CreateContainsPattern(filters.Country);
            merchantsQuery = merchantsQuery.Where(x =>
                x.Address != null &&
                x.Address.Country != null &&
                EF.Functions.ILike(x.Address.Country, pattern, "\\"));
        }

        if (filters.Status.HasValue)
            merchantsQuery = merchantsQuery.Where(x => x.Status == filters.Status.Value);

        if (filters.BusinessType.HasValue)
            merchantsQuery = merchantsQuery.Where(x => x.BusinessType == filters.BusinessType.Value);

        int totalCount = await merchantsQuery.CountAsync(ct);

        merchantsQuery = ApplySorting(merchantsQuery, query.SortOrder);

        List<MerchantListItem> items = await merchantsQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new MerchantListItem(
                x.Id,
                x.KeycloakSubject,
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
            .ToListAsync(ct);

        return new PagedResponse<MerchantListItem>(
            Items: items,
            TotalCount: totalCount,
            PageNumber: query.PageNumber,
            PageSize: query.PageSize);
    }

    private static IQueryable<Merchant> ApplySorting(IQueryable<Merchant> query, string? sortOrder)
    {
        return sortOrder switch
        {
            "firstName" => query.OrderBy(x => x.FirstName).ThenBy(x => x.Id),
            "firstName_desc" => query.OrderByDescending(x => x.FirstName).ThenBy(x => x.Id),

            "lastName" => query.OrderBy(x => x.LastName).ThenBy(x => x.Id),
            "lastName_desc" => query.OrderByDescending(x => x.LastName).ThenBy(x => x.Id),

            "email" => query.OrderBy(x => x.Email).ThenBy(x => x.Id),
            "email_desc" => query.OrderByDescending(x => x.Email).ThenBy(x => x.Id),

            "companyName" => query.OrderBy(x => x.CompanyName).ThenBy(x => x.Id),
            "companyName_desc" => query.OrderByDescending(x => x.CompanyName).ThenBy(x => x.Id),

            "createdAt" => query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),
            "createdAt_desc" => query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id),

            "status" => query.OrderBy(x => x.Status).ThenBy(x => x.Id),
            "status_desc" => query.OrderByDescending(x => x.Status).ThenBy(x => x.Id),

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