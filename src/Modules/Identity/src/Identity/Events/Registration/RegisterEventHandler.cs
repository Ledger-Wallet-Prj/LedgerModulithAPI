using Identity.Data;
using Identity.Identity.Exceptions;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Identity.Identity.Events.Registration;

public sealed class RegisterEventHandler(IdentityContext db, ILogger<RegisterEventHandler> logger)
    : IAuthEventHandler
{
    public string EventType => KeycloakEventTypes.Register;

    public async Task HandleAsync(KeycloakEnvelope eventEnvolope, CancellationToken ct)
    {
        string? subject = eventEnvolope.Data.UserId;
        if (string.IsNullOrWhiteSpace(subject))
            throw new InvalidEventException("REGISTER event without user_id");

        DateTimeOffset timestamp = eventEnvolope.Timestamp;
        
        if (await db.Customers.AnyAsync(c => c.KeycloakSubject == subject, ct))
        {
            logger.LogInformation("Customer {Subject} already exists, skipping (event {EventId})", subject, eventEnvolope.EventId);
            return;
        }

        Dictionary<string, string> eventDetails = eventEnvolope.Data.Details ?? [];
        eventDetails.TryGetValue("email", out string? email);
        eventDetails.TryGetValue("first_name", out string? first);
        eventDetails.TryGetValue("last_name", out string? last);

        if (string.IsNullOrWhiteSpace(email))
            throw new InvalidEventException("REGISTER event without email");

        db.Customers.Add(new Customer
        {
            KeycloakSubject = subject,
            Email = email,
            FirstName = first ?? "",
            LastName = last ?? "",
            Status = CustomerStatus.Active,
            CreatedAt = timestamp
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Concurrent/duplicate delivery: the unique index on KeycloakSubject made it a no-op.
            logger.LogInformation("Duplicate REGISTER for {Subject} ignored", subject);
        }
    }
}
