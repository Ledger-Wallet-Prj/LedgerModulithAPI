using Identity.Identity.Exceptions;
using Identity.Identity.Features.Shared.Events;
using Identity.Identity.Models;

namespace Identity.Identity.Features.Shared.Sync;

internal static class UserProfileSync
{
    // Events for one user can arrive out of order (they live on different topics: REGISTER, VERIFY_EMAIL, ...),
    // so each snapshot is applied last-writer-wins by Keycloak event time.
    public static bool IsStale(UserProfile existing, DateTimeOffset occurredAt) =>
        existing.IdentitySyncedAt is { } syncedAt && occurredAt < syncedAt;

    public static UserSnapshot RequireSnapshot(UserEventEnvelope e) =>
        e.Data.User ?? throw new InvalidEventException($"Event {e.EventId} ({e.Data.Type}) has no user snapshot.");

    public static void Apply(UserProfile profile, UserSnapshot u, DateTimeOffset occurredAt, string eventId)
    {
        if (string.IsNullOrWhiteSpace(u.Email))
            throw new InvalidEventException($"Event {eventId} has no email.");
        if (string.IsNullOrWhiteSpace(u.PhoneNumber))
            throw new InvalidEventException($"Event {eventId} has no phone number.");

        profile.FirstName = u.FirstName ?? string.Empty;
        profile.LastName = u.LastName ?? string.Empty;
        profile.Email = u.Email;
        profile.EmailVerified = u.EmailVerified;
        profile.PhoneNumber = u.PhoneNumber;
        profile.Address = MapAddress(u.Address);
        profile.IdentitySyncedAt = occurredAt;
    }

    public static void Touch(UserProfile profile, DateTimeOffset occurredAt) => profile.UpdatedAt = occurredAt;

    private static UserAddress? MapAddress(AddressSnapshot? a)
    {
        if (a is null) return null;

        string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

        UserAddress address = new(N(a.Street), N(a.Locality), N(a.PostalCode), N(a.Region), N(a.Country));
        return address is { Street: null, Locality: null, PostalCode: null, Region: null, Country: null }
            ? null
            : address;
    }
}