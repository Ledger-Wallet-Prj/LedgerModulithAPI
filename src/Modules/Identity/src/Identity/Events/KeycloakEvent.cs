using System.Text.Json.Serialization;

namespace Identity.Identity.Events;

public sealed record KeycloakEnvelope(
    [property: JsonPropertyName("event_id")] Guid EventId,
    [property: JsonPropertyName("event_type")] string EventType,
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("data")] KeycloakEventData Data);

public sealed record KeycloakEventData(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("user_id")] string? UserId,
    [property: JsonPropertyName("realm_id")] string? RealmId,
    [property: JsonPropertyName("details")] Dictionary<string, string>? Details,
    [property: JsonPropertyName("roles")] List<string> Roles,
    [property: JsonPropertyName("user")] KeycloakUserSnapshot? User);

public sealed record KeycloakUserSnapshot(
    [property: JsonPropertyName("email")] string? Email,
    [property: JsonPropertyName("email_verified")] bool EmailVerified,
    [property: JsonPropertyName("first_name")] string? FirstName,
    [property: JsonPropertyName("last_name")] string? LastName,
    [property: JsonPropertyName("phone_number")] string? PhoneNumber,
    [property: JsonPropertyName("address")] KeycloakAddress? Address);


public sealed record KeycloakAddress(
    [property: JsonPropertyName("street")] string? Street,
    [property: JsonPropertyName("locality")] string? Locality,
    [property: JsonPropertyName("region")] string? Region,
    [property: JsonPropertyName("postal_code")] string? PostalCode,
    [property: JsonPropertyName("country")] string? Country);


public static class KeycloakEventTypes
{
    public const string Register = "REGISTER";
    public const string Login = "LOGIN";
    public const string LoginError = "LOGIN_ERROR";
    public const string UpdateProfile = "UPDATE_PROFILE";
    public const string UpdateEmail = "UPDATE_EMAIL";
    public const string VerifyEmail = "VERIFY_EMAIL";
}
