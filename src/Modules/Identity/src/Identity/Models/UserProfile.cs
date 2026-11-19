using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public abstract class UserProfile : IConcurrencyEntity, ICreatedEntity, IModifiedEntity
{
    public Guid Id { get; set; }

    // Keycloak identity
    public string KeycloakSubject { get; set; } = string.Empty;

    // Personal information
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    // Contact information
    public string Email { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
    public bool PhoneNumberConfirmed { get; set; }

    // Address
    public UserAddress? Address { get; set; }

    // Account status
    public DateTimeOffset? IdentitySyncedAt { get; set; }

    // Auditing
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Optimistic concurrency
    public long Version { get; set; }
}

public sealed record UserAddress(
    string? Street,
    string? Locality,
    string? PostalCode,
    string? Region,
    string? Country);