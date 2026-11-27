using BuildingBlocks.Core.Security;
using Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace Identity.Extensions;

public sealed class UserIdResolver(IdentityContext context) : IUserIdResolver
{
    public async Task<Guid?> ResolveAsync(string keycloakSubject, CancellationToken cancellationToken = default)
    {
        Guid? customerId = await context.Customers
            .Where(x => x.KeycloakSubject == keycloakSubject)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (customerId.HasValue)
            return customerId;

        Guid? merchantId = await context.Merchants
            .Where(x => x.KeycloakSubject == keycloakSubject)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (merchantId.HasValue)
            return merchantId;

        return await context.Agents
            .Where(x => x.KeycloakSubject == keycloakSubject)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }
}