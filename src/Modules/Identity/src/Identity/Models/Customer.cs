using BuildingBlocks.Core.Model;
using Identity.Identity.Events;

namespace Identity.Identity.Models;

public sealed class Customer : IConcurrencyEntity, ICreatedEntity, IModifiedEntity
{
    public Guid Id { get; set; }
    public string KeycloakSubject { get; set; } = string.Empty; // unique index

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
    public bool PhoneNumberConfirmed { get; set; }

    public Address? Address { get; set; }

    public CustomerStatus Status { get; set; } = CustomerStatus.Active;

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public long Version { get; set; } // concurrency token

    /// <summary>Timestamp of the newest Keycloak snapshot applied. Older events are ignored.</summary>
    public DateTimeOffset? IdentitySyncedAt { get; set; }

    // public Merchant? Merchant { get; set; }
    // public Agent? Agent { get; set; }
}

public enum CustomerStatus
{
    Active,
    Suspended,
    Closed
}


public sealed record Address(
    string? Street,
    string? Locality,
    string? PostalCode,
    string? Region,
    string? Country)
{
    public static Address? From(KeycloakAddress? k) =>
        (k is null) ||
        (k.Street is null && k.Locality is null && k.Region is null && k.PostalCode is null && k.Country is null)
            ? null : new Address(k.Street, k.Locality, k.PostalCode, k.Region, k.Country);
}