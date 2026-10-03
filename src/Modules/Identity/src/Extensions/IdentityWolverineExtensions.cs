using Identity.Data;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;

namespace Identity.Extensions;

public static class IdentityWolverineExtensions
{
    public static WolverineOptions AddIdentityWolverineStore(
        this WolverineOptions options,
        string connectionString)
    {
        options
            .PersistMessagesWithPostgresql(connectionString, role: MessageStoreRole.Ancillary)
            .Enroll<IdentityContext>();
        
        return options;
    }
}