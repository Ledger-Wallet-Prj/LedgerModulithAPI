using Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Wallet.Data;
using Wallet.Wallet.Models;

namespace Wallet.Wallet.Features.CreateWallet;

/// <summary>
/// Wolverine handler. Reacts to Identity's CustomerRegistered
/// and creates the customer's default personal wallet. Idempotent: safe under redelivery.
/// </summary>
public static class CustomerRegisteredHandler
{
    public static async Task Handle(
        CustomerRegistered message,
        WalletContext db,
        ILogger logger,
        CancellationToken ct)
    {
        bool exists = await db.Wallets.AnyAsync(w =>
            w.CustomerId == message.CustomerId
            && w.WalletType == WalletType.Personal
            && w.Currency == WalletDefaults.Currency, ct);

        if (exists)
        {
            logger.LogInformation("Wallet for customer {CustomerId} already exists, skipping", message.CustomerId);
            return;
        }

        db.Wallets.Add(new WalletEntity
        {
            Id = Guid.CreateVersion7(),
            CustomerId = message.CustomerId,
            WalletType = WalletType.Personal,
            Currency = WalletDefaults.Currency,
            Status = WalletStatus.PendingActivation, // activated after ledger account is linked
            Tier = WalletTier.Basic,                 // new customers start at KYC level 0/1
            CreatedAt = DateTimeOffset.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Created wallet for customer {CustomerId}", message.CustomerId);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Concurrent redelivery lost the race; the unique index made it a no-op.
            logger.LogInformation("Duplicate wallet creation for customer {CustomerId} ignored", message.CustomerId);
        }
    }
}