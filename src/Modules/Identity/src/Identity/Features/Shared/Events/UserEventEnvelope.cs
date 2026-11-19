using System.Text.Json;

namespace Identity.Identity.Features.Shared.Events;

// Shape of the (Debezium-expanded) Kafka value produced by the Keycloak outbox listener.
public sealed record UserEventEnvelope(
    Guid EventId,
    string EventType,
    DateTimeOffset Timestamp,
    UserEventData Data);

public sealed record UserEventData(
    string Type,
    string? Role,
    string[]? Roles,
    string UserId,
    string? ClientId,
    UserSnapshot? User,
    Dictionary<string, string?>? Details);

// Full profile state at the moment the event.
public sealed record UserSnapshot(
    string? Email,
    bool EmailVerified,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    AddressSnapshot? Address,
    MerchantSnapshot? Merchant);

public sealed record AddressSnapshot(
    string? Street,
    string? Locality,
    string? Region,
    string? PostalCode,
    string? Country);

public sealed record MerchantSnapshot(
    string? CompanyName,
    string? PanNumber,
    string? BusinessType);

public static class UserEventTypes
{
    public const string Register = "REGISTER";
    public const string VerifyEmail = "VERIFY_EMAIL";
    public const string UpdateProfile = "UPDATE_PROFILE";
    public const string UpdateEmail = "UPDATE_EMAIL";
    public const string UpdateEmailError = "UPDATE_EMAIL_ERROR";
}

public static class UserRoles
{
    public const string Customer = "customer";
    public const string Merchant = "merchant";
    public const string Agent = "agent";
}

public static class UserEventJson
{
    // event_id -> EventId, user_id -> UserId, pan_number -> PanNumber ...
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };
}

// Wolverine messages (one per aggregate that has a sync slice)
public sealed record SyncCustomerCommand(UserEventEnvelope Event);

public sealed record SyncMerchantCommand(UserEventEnvelope Event);