using Identity.Data;
using Microsoft.EntityFrameworkCore;
using CustomerEntity = Identity.Identity.Models.Customer;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public static class GetAllCustomersHandler
{
    public static async Task<GetAllCustomersResponse> Handle(
        GetAllCustomersQuery query,
        IdentityContext db,
        CancellationToken ct)
    {
        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, 100);

        IQueryable<CustomerEntity> customersQuery = db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Address))
        {
            string address = EscapeLikePattern(query.Address.Trim());
            string pattern = $"%{address}%";

            customersQuery = customersQuery.Where(x => 
                x.Address != null && EF.Functions.ILike(x.Address, pattern, "\\"));
        }

        if (query.Status.HasValue)
            customersQuery = customersQuery.Where(x => x.Status == query.Status.Value);

        int totalCount = await customersQuery.CountAsync(ct);

        List<CustomerListItem> customers = await customersQuery
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CustomerListItem(
                x.Id,
                x.FirstName,
                x.LastName,
                x.Email,
                x.PhoneNumber,
                x.Address,
                x.Status,
                x.CreatedAt))
            .ToListAsync(ct);

        return new GetAllCustomersResponse(
            Items: customers,
            Page: page,
            PageSize: pageSize,
            TotalCount: totalCount);
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
}