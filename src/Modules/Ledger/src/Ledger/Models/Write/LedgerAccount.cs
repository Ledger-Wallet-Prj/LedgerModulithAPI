// namespace Ledger.Ledger.Models.Write;
//
// // Events
// public sealed record AccountOpened(
//     Guid AccountId,
//     string Code,
//     string Name,
//     AccountClass Class,
//     Direction NormalBalance,
//     string Currency,
//     Guid? ParentAccountId,
//     string? ExternalRef,
//     bool AllowNegative,
//     DateTimeOffset OpenedAt);
//
// public sealed record AccountFrozen(Guid AccountId, string Reason, string ActorId);
//
// public sealed record AccountUnfrozen(Guid AccountId, string Reason, string ActorId);
//
// public sealed record AccountClosed(Guid AccountId, string Reason, string ActorId);
//
// public sealed class LedgerAccount
// {
//     public Guid Id { get; private set; }
//     public AccountStatus Status { get; private set; }
//     public string Currency { get; private set; } = "";
//     public bool AllowNegative { get; private set; }
//
//     public void Apply(AccountOpened e)
//     {
//         Id = e.AccountId;
//         Status = AccountStatus.Open;
//         Currency = e.Currency;
//         AllowNegative = e.AllowNegative;
//     }
//
//     public void Apply(AccountFrozen e) => Status = AccountStatus.Frozen;
//     public void Apply(AccountUnfrozen e) => Status = AccountStatus.Open;
//     public void Apply(AccountClosed e) => Status = AccountStatus.Closed;
//
//     public AccountFrozen Freeze(string reason, string actor)
//     {
//         if (Status != AccountStatus.Open) throw new DomainException("Only open accounts can be frozen.");
//         return new AccountFrozen(Id, reason, actor);
//     }
//
//     public AccountClosed Close(long currentBalance, string reason, string actor)
//     {
//         if (Status == AccountStatus.Closed) throw new DomainException("Already closed.");
//         if (currentBalance != 0) throw new DomainException("Balance must be zero to close.");
//         return new AccountClosed(Id, reason, actor);
//     }
// }
//
// public enum Direction
// {
//     Debit,
//     Credit
// }