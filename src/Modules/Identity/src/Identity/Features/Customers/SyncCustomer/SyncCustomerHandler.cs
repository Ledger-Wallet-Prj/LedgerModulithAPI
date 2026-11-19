using Identity.Data;
using Identity.Identity.Features.Shared.Events;
using Identity.Identity.Features.Shared.Sync;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Identity.Identity.Features.Customers.SyncCustomer;

// Handles REGISTER, VERIFY_EMAIL, UPDATE_PROFILE and UPDATE_EMAIL for customers.
public static class SyncCustomerHandler
{
    public static async Task Handle(
        SyncCustomerCommand command,
        IdentityContext db,
        ILogger<SyncCustomerCommandMarker> logger,
        CancellationToken ct)
    {
        UserEventEnvelope e = command.Event;
        UserSnapshot snapshot = UserProfileSync.RequireSnapshot(e);

        Customer? customer = await db.Customers
            .FirstOrDefaultAsync(x => x.KeycloakSubject == e.Data.UserId, ct);

        if (customer is null)
        {
            customer = new Customer
            {
                Id = Guid.NewGuid(),
                KeycloakSubject = e.Data.UserId,
                CreatedAt = e.Timestamp,
                Version = 1
            };
            
            UserProfileSync.Apply(customer, snapshot, e.Timestamp, e.EventId.ToString());
            
            db.Customers.Add(customer);
        }
        else
        {
            if (UserProfileSync.IsStale(customer, e.Timestamp))
            {
                logger.LogInformation("Skipping stale {Type} event {EventId} for customer {Subject}",
                    e.Data.Type, e.EventId, e.Data.UserId);
                return;
            }

            UserProfileSync.Apply(customer, snapshot, e.Timestamp, e.EventId.ToString());
            UserProfileSync.Touch(customer, e.Timestamp);
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Synced customer {Subject} from {Type} event {EventId}",
            e.Data.UserId, e.Data.Type, e.EventId);
    }
}

// Marker so the logger category is readable for a static handler class.
public sealed class SyncCustomerCommandMarker;