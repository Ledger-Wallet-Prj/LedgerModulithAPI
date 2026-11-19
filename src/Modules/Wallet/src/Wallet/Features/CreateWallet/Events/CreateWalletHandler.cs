// using System.Security.Cryptography;
// using System.Text;
// using Identity.Contracts.outbox;
// using JasperFx.Events;
// using Marten;
// using Microsoft.Extensions.Logging;
// using Wallet.Wallet.Models.Write;
// using Wolverine.Marten;
// using WalletAggregate = Wallet.Wallet.Models.Write.Wallet;
//
// namespace Wallet.Wallet.Features.CreateWallet.Events;
//
// /// <summary>
// /// Reacts to Identity's CustomerRegistered and opens the customer's default Personal wallet
// /// by starting a Marten event stream. Idempotent: the stream id is derived from
// /// (customer, type, currency), so a redelivery targets the same stream.
// /// </summary>
// [MartenStore(typeof(IWalletStore))]
// public static class CreateWalletHandler
// {
//     public static async Task Handle(
//         CustomerRegistered message,
//         IDocumentSession session,
//         ILogger logger,
//         CancellationToken ct)
//     {
//         Guid walletId = DeterministicWalletId(message.CustomerId, WalletType.Personal, WalletCurrency.NPR);
//
//         // Fast path for redelivery
//         StreamState? existing = await session.Events.FetchStreamStateAsync(walletId, ct);
//         if (existing is not null)
//         {
//             logger.LogInformation("Wallet for customer {CustomerId} already exists, skipping", message.CustomerId);
//             return;
//         }
//
//         session.Events.StartStream<WalletAggregate>(
//             walletId,
//             new WalletOpened(
//                 WalletId: walletId,
//                 OwnerUserId: message.CustomerId,
//                 OwnerMerchantId: null,
//                 Type: WalletType.Personal,
//                 Currency: WalletCurrency.NPR,
//                 Name: "Main Wallet",
//                 IsDefault: true,
//                 OpenedAt: DateTimeOffset.UtcNow));
//
//         // No SaveChanges needed: AutoApplyTransactions() makes Wolverine commit the session
//         // (events, inline projections, outbox) after the handler returns.
//         logger.LogInformation("Opening wallet {WalletId} for customer {CustomerId}", walletId, message.CustomerId);
//     }
//
//     // Same inputs => same id, so a concurrent duplicate collides on the stream id instead of creating a second wallet.
//     private static Guid DeterministicWalletId(Guid customerId, WalletType type, string currency)
//     {
//         byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes($"wallet:{customerId}:{type}:{currency}"));
//         return new Guid(hash);
//     }
// }