using Identity.Identity.Models;
using CustomerEntity = Identity.Identity.Models.Customer;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed record CustomerListItem(
    Guid CustomerId,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string? Address,
    CustomerStatus Status,
    DateTimeOffset CreatedAt)
{
    public static CustomerListItem From(CustomerEntity customer) =>
        new(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.PhoneNumber,
            customer.Address,
            customer.Status,
            customer.CreatedAt);
}

public sealed record GetAllCustomersResponse(
    IReadOnlyList<CustomerListItem> Items,
    int Page,
    int PageSize,
    int TotalCount);