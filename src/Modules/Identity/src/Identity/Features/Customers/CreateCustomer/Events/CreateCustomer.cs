using Identity.Contracts.outbox;
using Identity.Data;
using Identity.Identity.Events;
using Identity.Identity.Exceptions;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Wolverine.EntityFrameworkCore;

namespace Identity.Identity.Features.Customers.CreateCustomer.Events;

public sealed class CreateCustomerHandler(
    IDbContextOutbox<IdentityContext> outbox,
    ILogger<CreateCustomerHandler> logger) : IAuthEventHandler
{
    public string EventType => KeycloakEventTypes.Register;

    public async Task HandleAsync(KeycloakEnvelope eventEnvolope, CancellationToken ct)
    {
        IdentityContext db = outbox.DbContext;

        string? subject = eventEnvolope.Data.UserId;
        if (string.IsNullOrWhiteSpace(subject))
            throw new InvalidEventException("REGISTER event without user_id");

        DateTimeOffset timestamp = eventEnvolope.Timestamp;

        if (await db.Customers.AnyAsync(c => c.KeycloakSubject == subject, ct))
        {
            logger.LogInformation("Customer {Subject} already exists, skipping (event {EventId})", subject, eventEnvolope.EventId);
            return;
        }

        // Dictionary<string, string> eventDetails = eventEnvolope.Data.Details ?? [];
        // eventDetails.TryGetValue("email", out string? email);
        // eventDetails.TryGetValue("first_name", out string? first);
        // eventDetails.TryGetValue("last_name", out string? last);
        // eventDetails.TryGetValue("phoneNumber", out string? phoneNumber);

        // if (string.IsNullOrWhiteSpace(email))
        //     throw new InvalidEventException("REGISTER event without email");

        KeycloakUserSnapshot? userSnapshot = eventEnvolope.Data.User;

        if (userSnapshot is null)
            throw new InvalidEventException("REGISTER event without user snapshot");

        if (string.IsNullOrWhiteSpace(userSnapshot.Email))
            throw new InvalidEventException("REGISTER event without email");

        Customer customer = new()
        {
            Id = Guid.CreateVersion7(),
            KeycloakSubject = subject,
            Email = userSnapshot.Email.Trim().ToLowerInvariant(),
            FirstName = userSnapshot.FirstName ?? "",
            LastName = userSnapshot.LastName ?? "",
            PhoneNumber = userSnapshot.PhoneNumber ?? "",
            EmailVerified = userSnapshot.EmailVerified,
            Status = CustomerStatus.Active,
            CreatedAt = timestamp,
            Address = Address.From(userSnapshot.Address),
            IdentitySyncedAt = timestamp,
        };

        db.Customers.Add(customer);

        // Goes into the outbox table in the SAME transaction as the customer row.
        await outbox.PublishAsync(new CustomerRegistered(
            customer.Id,
            customer.Email,
            customer.FirstName,
            customer.LastName,
            customer.CreatedAt));

        try
        {
            // One commit: customer row + outbox row. Messages are flushed after commit.
            await outbox.SaveChangesAndFlushMessagesAsync(ct);
            logger.LogInformation("Customer {Subject} registered", subject);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // Duplicate delivery: the transaction rolled back, so no customer and no outbox message.
            if (pg.ConstraintName?.Contains("KeycloakSubject") == true)
                logger.LogInformation("Duplicate REGISTER for {Subject} ignored", subject);
            else
                logger.LogError("REGISTER for {Subject} violates {Constraint}", subject, pg.ConstraintName);
        }
    }
}