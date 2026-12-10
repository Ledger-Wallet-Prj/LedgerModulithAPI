using LedgerWallet.LedgerWallet.Models.Write;

namespace Tests.Wallet;

internal static class TestHelpers
{
    public static LedgerWallet.LedgerWallet.Models.Write.Wallet OpenWallet(Guid owner, decimal balance, string currency = "USD") =>
        LedgerWallet.LedgerWallet.Models.Write.Wallet.Create(new WalletOpened(
            Guid.NewGuid(), owner, WalletType.Personal, currency, "Main", true, balance, DateTimeOffset.UtcNow));

    /// <summary>Applies handler output to the wallet aggregate, like Marten would on the next load.</summary>
    public static void ApplyAll(this LedgerWallet.LedgerWallet.Models.Write.Wallet wallet, IEnumerable<object> events)
    {
        foreach (object e in events)
        {
            switch (e)
            {
                case WalletDebited d: wallet.Apply(d); break;
                case WalletCredited c: wallet.Apply(c); break;
                case WalletDebitRefunded r: wallet.Apply(r); break;
                case WalletOperationCancelled x: wallet.Apply(x); break;
                default: throw new NotSupportedException(e.GetType().Name);
            }
        }
    }
}