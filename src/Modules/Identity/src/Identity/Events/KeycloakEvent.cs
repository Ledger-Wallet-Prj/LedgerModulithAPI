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


// Message: :
// {
//      "data":
//     {
//         "type":"REGISTER",
//         "details":
//         {
//             "email":"test@test.com",
//             "code_id":"ZNDL8Dd2ioCTLwsml1Y-8488",
//             "username":"test",
//             "last_name":"Sample",
//             "first_name":"Test",
//             "auth_method":"openid-connect",
//             "redirect_uri":"http://localhost:5173/auth/callback",
//             "register_method":"form"
//         },
//         "user_id":"9befeaba-f6bc-488d-a2bc-a04aa9c39d82",
//         "realm_id":"b89bda10-87fb-41eb-96bc-65a5b89b2b5e",
//         "client_id":"ledger-bff",
//         "ip_address":"10.89.2.10",
//         "realm_name":"ledger-realm"
//     },
//     "event_id":"2783af64-9d85-4910-a8cc-732307039cfb",
//     "timestamp":"2026-10-02T02:50:41.183Z",
//     "event_type":"user_event"
// }


// Message: : 
// {
//      "data":
//     {
//         "type":"LOGIN",
//         "details":
//         {
//             "code_id":"ooxbnmfS8LB_EMF4ENXfzyV4",
//             "consent":"no_consent_required",
//             "username":"sample1",
//             "auth_method":"openid-connect",
//             "redirect_uri":"http://localhost:5173/auth/callback",
//             "response_mode":"query",
//             "response_type":"code"
//         },
//         "user_id":"c929f28f-14d3-4f7b-b5ba-0096ed026efb",
//         "realm_id":"b89bda10-87fb-41eb-96bc-65a5b89b2b5e",
//         "client_id":"ledger-bff",
//         "ip_address":"10.89.2.10",
//         "realm_name":"ledger-realm",
//         "session_id":"ooxbnmfS8LB_EMF4ENXfzyV4"
//     },
//     "event_id":"e915c353-4a99-40e4-9efb-838db29195a5",
//     "timestamp":"2026-10-02T02:52:39.547Z",
//     "event_type":"user_event"
// }
