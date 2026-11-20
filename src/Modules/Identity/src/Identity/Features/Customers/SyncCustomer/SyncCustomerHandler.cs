using BuildingBlocks.Core.Events.IntegrationEvents;
using Identity.Data;
using Identity.Identity.Features.Shared.Events;
using Identity.Identity.Features.Shared.Sync;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Identity.Identity.Features.Customers.SyncCustomer;

// Handles REGISTER, VERIFY_EMAIL, UPDATE_PROFILE and UPDATE_EMAIL for customers.
public static class SyncCustomerHandler
{
    public static async Task Handle(
        SyncCustomerCommand command,
        IDbContextOutbox<IdentityContext> outbox,
        ILogger<SyncCustomerCommandMarker> logger,
        CancellationToken ct)
    {
        IdentityContext db = outbox.DbContext;

        UserEventEnvelope eventEnvelope = command.Event;
        UserSnapshot snapshot = UserProfileSync.RequireSnapshot(eventEnvelope);

        Customer? customer = await db.Customers
            .FirstOrDefaultAsync(x => x.KeycloakSubject == eventEnvelope.Data.UserId, ct);

        if (customer is null)
        {
            customer = new Customer
            {
                Id = Guid.NewGuid(),
                KeycloakSubject = eventEnvelope.Data.UserId,
                CreatedAt = eventEnvelope.Timestamp,
                Version = 1
            };

            UserProfileSync.Apply(customer, snapshot, eventEnvelope.Timestamp, eventEnvelope.EventId.ToString());

            db.Customers.Add(customer);

            await outbox.PublishAsync(new CustomerCreated(customer.Id, eventEnvelope.Timestamp));
        }
        else
        {
            if (UserProfileSync.IsStale(customer, eventEnvelope.Timestamp))
            {
                logger.LogInformation("Skipping stale {Type} event {EventId} for customer {Subject}",
                    eventEnvelope.Data.Type, eventEnvelope.EventId, eventEnvelope.Data.UserId);
                return;
            }

            UserProfileSync.Apply(customer, snapshot, eventEnvelope.Timestamp, eventEnvelope.EventId.ToString());
            UserProfileSync.Touch(customer, eventEnvelope.Timestamp);
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Synced customer {Subject} from {Type} event {EventId}",
            eventEnvelope.Data.UserId, eventEnvelope.Data.Type, eventEnvelope.EventId);
    }
}

// Marker so the logger category is readable for a static handler class.
public sealed class SyncCustomerCommandMarker;