using Marten;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Transaction.Transaction.Features;

namespace Tests.Transaction;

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
                _ => [a!]!
            })
            .Where(_ => true)
            .ToList();

    public static IEnumerable<T> AppendedEvents<T>(this IDocumentSession session) => session.Appended().OfType<T>();
}