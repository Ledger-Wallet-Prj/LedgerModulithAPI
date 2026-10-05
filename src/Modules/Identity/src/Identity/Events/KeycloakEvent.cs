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
    [property: JsonPropertyName("details")] Dictionary<string, string>? Details);


public static class KeycloakEventTypes
{
    public const string Register = "REGISTER";
    public const string Login = "LOGIN";
    public const string LoginError = "LOGIN_ERROR";
    public const string UpdateProfile = "UPDATE_PROFILE";
}
