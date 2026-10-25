using Identity.Data;
using Identity.Identity.Events;
using Identity.Identity.Exceptions;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Identity.Identity.Features.Customers.SyncCustomer;

/// <summary>Thrown so the consumer retries: this update overtook the REGISTER event.</summary>
public sealed class CustomerNotSyncedYetException(string subject) 
    : Exception($"Customer row for {subject} does not exist yet");

public abstract class ProfileSyncHandlerBase(IdentityContext db, ILogger logger) : IAuthEventHandler
{
    public abstract string EventType { get; }

    public async Task HandleAsync(KeycloakEnvelope e, CancellationToken ct)
    {
        string? subject = e.Data.UserId;
        if (string.IsNullOrWhiteSpace(subject)) throw new InvalidEventException($"{EventType} without user_id");
        if (e.Data.User is not { } snapshot) return;

        Customer? c = await db.Customers.FirstOrDefaultAsync(x => x.KeycloakSubject == subject, ct);

        if (c is null)
        {
            // Topics are consumed independently. Retry for customers; staff users never get a row.
            if (e.Data.Roles.Contains("customer")) throw new CustomerNotSyncedYetException(subject);
            return;
        }

        if (c.IdentitySyncedAt is { } watermark && e.Timestamp < watermark) return; // stale or reordered

        c.ApplyProfile(snapshot, e.Timestamp);

        try
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Customer {Subject} synced from Keycloak ({Type})", subject, EventType);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // Permanent: retrying would fail the same way.
            logger.LogError("{Type} for {Subject} violates {Constraint} (email or phone in use), skipped",
                EventType, subject, pg.ConstraintName);
        }
    }
}

public sealed class ProfileUpdatedHandler(IdentityContext db, ILogger<ProfileUpdatedHandler> l) : ProfileSyncHandlerBase(db, l)
{
    public override string EventType => KeycloakEventTypes.UpdateProfile;
}

public sealed class EmailUpdatedHandler(IdentityContext db, ILogger<EmailUpdatedHandler> l) : ProfileSyncHandlerBase(db, l)
{
    public override string EventType => KeycloakEventTypes.UpdateEmail;
}

public sealed class EmailVerifiedHandler(IdentityContext db, ILogger<EmailVerifiedHandler> l) : ProfileSyncHandlerBase(db, l)
{
    public override string EventType => KeycloakEventTypes.VerifyEmail;
}