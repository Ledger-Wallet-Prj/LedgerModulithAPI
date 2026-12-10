using Marten;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Transaction.Transaction.Features;

namespace Transaction.Transaction.Tests;

internal static class TestHelpers
{
    public static readonly ILogger<TransferMoneySaga> SagaLog = NullLogger<TransferMoneySaga>.Instance;

    public static IDocumentSession NewSession() => Substitute.For<IDocumentSession>();

    /// <summary>Everything appended to any stream through the substituted session.</summary>
    public static List<object> Appended(this IDocumentSession session) =>
        session.Events.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == "Append")
            .SelectMany(c => c.GetArguments())
            .SelectMany(a => a switch
            {
                object[] arr => arr,
                IEnumerable<object> e => e,
                _ => new[] { a }
            })
            .Where(a => a is not null)
            .Cast<object>()
            .ToList();

    public static IEnumerable<T> AppendedEvents<T>(this IDocumentSession session) => session.Appended().OfType<T>();

    public static Wallet OpenWallet(Guid owner, decimal balance, string currency = "USD") =>
        Wallet.Create(new WalletOpened(
            Guid.NewGuid(), owner, WalletType.Personal, currency, "Main", true, balance, DateTimeOffset.UtcNow));

    /// <summary>Applies handler output to the wallet aggregate, like Marten would on the next load.</summary>
    public static void ApplyAll(this Wallet wallet, IEnumerable<object> events)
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