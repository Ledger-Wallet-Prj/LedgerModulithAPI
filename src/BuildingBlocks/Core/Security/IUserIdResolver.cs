namespace BuildingBlocks.Core.Security;

public interface IUserIdResolver
{
    Task<Guid?> ResolveAsync(string keycloakSubject, CancellationToken cancellationToken = default);
}