using Identity.Identity.Models;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersQuery(
    int Page = 1,
    int PageSize = 20,
    string? Address = null,
    CustomerStatus? Status = null);