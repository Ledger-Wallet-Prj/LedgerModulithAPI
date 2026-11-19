using Identity.Data;
using Identity.Identity.Exceptions;
using Identity.Identity.Features.Shared.Events;
using Identity.Identity.Features.Shared.Sync;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Identity.Identity.Features.Merchants.SyncMerchant;

// Handles REGISTER, VERIFY_EMAIL, UPDATE_PROFILE and UPDATE_EMAIL for merchants.
public static class SyncMerchantHandler
{
    public static async Task Handle(
        SyncMerchantCommand command,
        IdentityContext db,
        ILogger<SyncMerchantCommandMarker> logger,
        CancellationToken ct)
    {
        UserEventEnvelope e = command.Event;
        UserSnapshot snapshot = UserProfileSync.RequireSnapshot(e);

        MerchantSnapshot m = snapshot.Merchant
            ?? throw new InvalidEventException($"Event {e.EventId} for a merchant has no merchant details.");

        if (string.IsNullOrWhiteSpace(m.CompanyName) || string.IsNullOrWhiteSpace(m.PanNumber))
            throw new InvalidEventException($"Event {e.EventId} has incomplete merchant details.");

        BusinessType businessType = Enum.TryParse(m.BusinessType, ignoreCase: true, out BusinessType parsed)
            ? parsed
            : BusinessType.Other;

        Merchant? merchant = await db.Merchants
            .FirstOrDefaultAsync(x => x.KeycloakSubject == e.Data.UserId, ct);

        if (merchant is null)
        {
            merchant = new Merchant
            {
                Id = Guid.NewGuid(),
                KeycloakSubject = e.Data.UserId,
                CreatedAt = e.Timestamp,
                Version = 1
            };
            
            UserProfileSync.Apply(merchant, snapshot, e.Timestamp, e.EventId.ToString());
            
            merchant.CompanyName = m.CompanyName;
            merchant.PanNumber = m.PanNumber;
            merchant.BusinessType = businessType;
            
            db.Merchants.Add(merchant);
        }
        else
        {
            if (UserProfileSync.IsStale(merchant, e.Timestamp))
            {
                logger.LogInformation("Skipping stale {Type} event {EventId} for merchant {Subject}",
                    e.Data.Type, e.EventId, e.Data.UserId);
                return;
            }

            UserProfileSync.Apply(merchant, snapshot, e.Timestamp, e.EventId.ToString());
            
            merchant.CompanyName = m.CompanyName;
            merchant.PanNumber = m.PanNumber;
            merchant.BusinessType = businessType;
            
            UserProfileSync.Touch(merchant, e.Timestamp);
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Synced merchant {Subject} from {Type} event {EventId}",
            e.Data.UserId, e.Data.Type, e.EventId);
    }
}

public sealed class SyncMerchantCommandMarker;