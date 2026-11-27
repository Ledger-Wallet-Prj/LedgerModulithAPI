using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Core.Security;

public interface ICurrentUserProvider
{
    bool IsAuthenticated { get; }

    string? KeycloakSubject { get; }

    Task<Guid?> GetCurrentUserIdAsync(CancellationToken ct = default);
}

public sealed class CurrentUserProvider(IHttpContextAccessor httpContextAccessor, IUserIdResolver userIdResolver, ILogger<CurrentUserProvider> logger)
    : ICurrentUserProvider
{
    private Guid? _userId;
    private bool _resolved;

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? KeycloakSubject => Principal?.FindFirstValue("sub");
    

    public async Task<Guid?> GetCurrentUserIdAsync(CancellationToken ct = default)
    {
        if (_resolved) return _userId;

        logger.LogInformation($"get current subject id: {KeycloakSubject}");
        
        if (!IsAuthenticated || string.IsNullOrWhiteSpace(KeycloakSubject))
        {
            _resolved = true;
            return null;
        }

        _userId = await userIdResolver.ResolveAsync(KeycloakSubject, ct);
        _resolved = true;

        logger.LogInformation($"get current user id: {_userId}");
        
        return _userId;
    }
}