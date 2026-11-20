using BuildingBlocks.Core.Events.IntegrationEvents;
using Identity.Data;
using Identity.Identity.Exceptions;
using Identity.Identity.Features.Shared.Events;
using Identity.Identity.Features.Shared.Sync;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Identity.Identity.Features.Merchants.SyncMerchant;

// Handles REGISTER, VERIFY_EMAIL, UPDATE_PROFILE and UPDATE_EMAIL for merchants.
public static class SyncMerchantHandler
{
    public static async Task Handle(
        SyncMerchantCommand command,
        IDbContextOutbox<IdentityContext> outbox,
        ILogger<SyncMerchantCommandMarker> logger,
        CancellationToken ct)
    {
        IdentityContext db = outbox.DbContext;

        UserEventEnvelope eventEnvelope = command.Event;
        UserSnapshot snapshot = UserProfileSync.RequireSnapshot(eventEnvelope);

        MerchantSnapshot m = snapshot.Merchant ?? throw new InvalidEventException(
            $"Event {eventEnvelope.EventId} for a merchant has no merchant details.");

        if (string.IsNullOrWhiteSpace(m.CompanyName) || string.IsNullOrWhiteSpace(m.PanNumber))
            throw new InvalidEventException($"Event {eventEnvelope.EventId} has incomplete merchant details.");

        BusinessType businessType = Enum.TryParse(m.BusinessType, ignoreCase: true, out BusinessType parsed)
            ? parsed
            : BusinessType.Other;

        Merchant? merchant = await db.Merchants
            .FirstOrDefaultAsync(x => x.KeycloakSubject == eventEnvelope.Data.UserId, ct);

        if (merchant is null)
        {
            merchant = new Merchant
            {
                Id = Guid.NewGuid(),
                KeycloakSubject = eventEnvelope.Data.UserId,
                CreatedAt = eventEnvelope.Timestamp,
                Version = 1
            };

            UserProfileSync.Apply(merchant, snapshot, eventEnvelope.Timestamp, eventEnvelope.EventId.ToString());

            merchant.CompanyName = m.CompanyName;
            merchant.PanNumber = m.PanNumber;
            merchant.BusinessType = businessType;

            db.Merchants.Add(merchant);

            await outbox.PublishAsync(new MerchantCreated(merchant.Id, eventEnvelope.Timestamp));
        }
        else
        {
            if (UserProfileSync.IsStale(merchant, eventEnvelope.Timestamp))
            {
                logger.LogInformation("Skipping stale {Type} event {EventId} for merchant {Subject}",
                    eventEnvelope.Data.Type, eventEnvelope.EventId, eventEnvelope.Data.UserId);
                return;
            }

            UserProfileSync.Apply(merchant, snapshot, eventEnvelope.Timestamp, eventEnvelope.EventId.ToString());

            merchant.CompanyName = m.CompanyName;
            merchant.PanNumber = m.PanNumber;
            merchant.BusinessType = businessType;

            UserProfileSync.Touch(merchant, eventEnvelope.Timestamp);
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Synced merchant {Subject} from {Type} event {EventId}",
            eventEnvelope.Data.UserId, eventEnvelope.Data.Type, eventEnvelope.EventId);
    }
}

public sealed class SyncMerchantCommandMarker;