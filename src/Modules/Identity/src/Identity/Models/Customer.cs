using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public sealed class Customer : IConcurrencyEntity
{
    public Guid Id { get; private set; }
    public string KeycloakSubject { get; private set; } = string.Empty; // unique index
    
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    
    public string Email { get; private set; } = string.Empty;
    public bool EmailConfirmed { get; private set; }
    
    public string PhoneNumber { get; private set; } = string.Empty;
    public bool PhoneNumberConfirmed { get; private set; }
    
    public CustomerStatus Status { get; private set; }
    
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    
    public long Version { get; set; } // concurrency token
}

public enum CustomerStatus
{
    Active,
    Suspended,
    Closed
}