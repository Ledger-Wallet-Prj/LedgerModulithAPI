namespace Identity.Identity.Events;

public interface IAuthEventHandler
{
    string EventType { get; }                       // e.g. "REGISTER"
    Task HandleAsync(KeycloakEnvelope envelope, CancellationToken ct);
}