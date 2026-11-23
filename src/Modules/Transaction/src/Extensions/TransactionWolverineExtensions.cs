using Transaction.Data;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;

namespace Transaction.Extensions;

public static class TransactionWolverineExtensions
{
    public static WolverineOptions AddTransactionWolverineStore(this WolverineOptions options, string connectionString)
    {
        options
            .PersistMessagesWithPostgresql(connectionString, role: MessageStoreRole.Ancillary)
            .Enroll<TransactionContext>();

        return options;
    }
}