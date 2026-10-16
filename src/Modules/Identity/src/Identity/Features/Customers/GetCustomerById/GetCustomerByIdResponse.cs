using Identity.Identity.Models;

namespace Identity.Identity.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdResponse(
    Guid CustomerId,
    string FirstName,
    string LastName,
    string Email,
    bool EmailConfirmed,
    string PhoneNumber,
    bool PhoneNumberConfirmed,
    string? Address,
    CustomerStatus Status,
    DateTimeOffset CreatedAt);