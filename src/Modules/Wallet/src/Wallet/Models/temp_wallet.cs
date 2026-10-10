// namespace Wallet.Wallet.Models;
//
//
// public class Wallet
// {
//     public Guid Id { get; set; }
//     public Guid OwnerUserId { get; set; }
//     public Guid? OwnerMerchantId { get; set; }
//     public WalletType Type { get; set; }
//     public string Currency { get; set; } = string.Empty;
//     public string Name { get; set; } = string.Empty;
//     public WalletStatus Status { get; set; }
//     public bool IsDefault { get; set; }
//     public int KycLevel { get; set; }
//
//     public long Balance { get; set; } // ledger balance
//     
//     
//     // public Dictionary<Guid, long> Reservations { get; set; } = new(); // txnId -> amount
//     // public HashSet<Guid> AppliedLegIds { get; set; } = new(); // idempotency (prune on snapshot)
//     //
//     // public long Reserved => Reservations.Values.Sum();
//     // public long Available => Balance - Reserved;
//
//     // Aggregates
//     public void Apply(WalletOpened @event)
//     {
//         Id = @event.WalletId;
//         OwnerUserId = @event.OwnerUserId;
//         OwnerMerchantId = @event.OwnerMerchantId;
//         Type = @event.Type;
//         Currency = @event.Currency;
//         Name = @event.Name;
//         IsDefault = @event.IsDefault;
//         Status = WalletStatus.Active;
//     }
//
//     public void Apply(WalletRenamed @event) => Name = @event.NewName;
//     public void Apply(WalletSetAsDefault _) => IsDefault = true;
//
//     // public void Apply(WalletCredited @event)
//     // {
//     //     Balance = @event.BalanceAfter;
//     //     AppliedLegIds.Add(@event.LegId);
//     // }
//     //
//     // public void Apply(WalletDebited @event)
//     // {
//     //     Balance = @event.BalanceAfter;
//     //     AppliedLegIds.Add(@event.LegId);
//     // }
//
//     // public void Apply(FundsReserved @event) => Reservations[@event.TransactionId] = @event.Amount;
//     //
//     // public void Apply(ReservationCaptured @event)
//     // {
//     //     Reservations.Remove(@event.TransactionId);
//     //     Balance = @event.BalanceAfter;
//     // }
//
//     // public void Apply(ReservationReleased @event) => Reservations.Remove(@event.TransactionId);
//     
//     // public void Apply(WalletDebitReversed @event) => Balance = @event.BalanceAfter;
//     // public void Apply(WalletCreditReversed @event) => Balance = @event.BalanceAfter;
//     public void Apply(WalletFrozen _) => Status = WalletStatus.Frozen;
//     public void Apply(WalletUnfrozen _) => Status = WalletStatus.Active;
//     public void Apply(WalletClosed _) => Status = WalletStatus.Closed;
//     public void Apply(WalletLimitPolicyChanged @event) => KycLevel = @event.KycLevel;
//
//     // ---- Decisions (validation, return events) ----
//     // public FundsReserved Reserve(Guid txnId, long amount, DateTimeOffset expires, DateTimeOffset now)
//     // {
//     //     if (Status != WalletStatus.Active) throw new DomainException("Wallet not active");
//     //     if (amount <= 0) throw new DomainException("Invalid amount");
//     //     if (Available < amount && Type != WalletType.System) throw new DomainException("Insufficient funds");
//     //     return new FundsReserved(Id, txnId, amount, expires, now);
//     // }
//     //
//     // public WalletCredited? Credit(Guid txnId, Guid legId, long amount, Guid? from, string reason, DateTimeOffset now)
//     // {
//     //     if (AppliedLegIds.Contains(legId)) return null; // idempotent replay
//     //     if (Status == WalletStatus.Closed) throw new DomainException("Wallet closed");
//     //     return new WalletCredited(Id, txnId, legId, amount, from, reason, Balance + amount, now);
//     // }
// }
//
//
//
//
// public class DomainException : Exception
// {
//     public DomainException(string invalidAmount)
//     {
//         throw new NotImplementedException();
//     }
// }
//
//
//
//
//
//
//
//
//
//
//
// // ---------------------------------- events
//
// namespace Wallet.Wallet.Models.Write;
//
// // Stream key: Guid WalletId
//
//
// // Events
// public record WalletOpened(
//     Guid WalletId,
//     Guid OwnerUserId,
//     Guid? OwnerMerchantId,
//     WalletType Type,
//     string Currency,
//     string Name,
//     bool IsDefault,
//     DateTimeOffset OpenedAt);
//
// public record WalletRenamed(Guid WalletId, string NewName);
//
// public record WalletSetAsDefault(Guid WalletId);
//
// // money in
// public record WalletCredited(
//     Guid WalletId,
//     Guid TransactionId,
//     Guid LegId,
//     long Amount,
//     Guid? CounterpartyWalletId,
//     string Reason,
//     long BalanceAfter,
//     DateTimeOffset CreditedAt);
//
// // money out
// public record WalletDebited(
//     Guid WalletId,
//     Guid TransactionId,
//     Guid LegId,
//     long Amount,
//     Guid? CounterpartyWalletId,
//     string Reason,
//     long BalanceAfter,
//     DateTimeOffset DebitedAt);
//
// // reserve-then-capture (used by the saga so a debit can be safely rolled back)
// // public record FundsReserved(
// //     Guid WalletId,
// //     Guid TransactionId,
// //     long Amount,
// //     DateTimeOffset ExpiresAt,
// //     DateTimeOffset ReservedAt);
//
// // public record ReservationCaptured(Guid WalletId, Guid TransactionId, long BalanceAfter, DateTimeOffset At);
//
// // public record ReservationReleased(Guid WalletId, Guid TransactionId, string Reason, DateTimeOffset At);
//
// // compensation
// // public record WalletDebitReversed(
// //     Guid WalletId,
// //     Guid TransactionId,
// //     Guid OriginalLegId,
// //     long Amount,
// //     long BalanceAfter,
// //     DateTimeOffset At);
// //
// // public record WalletCreditReversed(
// //     Guid WalletId,
// //     Guid TransactionId,
// //     Guid OriginalLegId,
// //     long Amount,
// //     long BalanceAfter,
// //     DateTimeOffset At);
//
//
// // lifecycle / compliance
// public record WalletFrozen(Guid WalletId, string Reason, Guid? ByUserId, DateTimeOffset At);
//
// public record WalletUnfrozen(Guid WalletId, Guid? ByUserId, DateTimeOffset At);
//
// public record WalletClosed(Guid WalletId, DateTimeOffset At);
//
// public record WalletLimitPolicyChanged(Guid WalletId, int KycLevel, DateTimeOffset At);
//
