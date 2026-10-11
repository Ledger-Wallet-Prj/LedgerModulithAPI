namespace Identity.Contracts.outbox;

/// <summary>
/// Published by Identity (via the transactional outbox) after a customer row is committed.
/// Keycloak details (subject, event shape) never appear here.
/// </summary>
public sealed record CustomerRegistered(
    Guid CustomerId,
    string Email,
    string FirstName,
    string LastName,
    DateTimeOffset RegisteredAt);