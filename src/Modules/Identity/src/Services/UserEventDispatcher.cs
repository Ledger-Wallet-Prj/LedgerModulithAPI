using Identity.Identity.Exceptions;
using Identity.Identity.Features.Shared.Events;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace Identity.Services;

// Routes a Keycloak user event to the vertical slice that owns it. Scoped (IMessageBus is scoped).
public sealed class UserEventDispatcher(IMessageBus bus, ILogger<UserEventDispatcher> logger)
{
    public async Task DispatchAsync(UserEventEnvelope e, CancellationToken ct)
    {
        switch (e.Data.Type)
        {
            case UserEventTypes.Register:
            case UserEventTypes.VerifyEmail:
            case UserEventTypes.UpdateProfile:
            case UserEventTypes.UpdateEmail:
                await RouteByRole(e, ct);
                break;

            // Nothing changed on the user: the email change was cancelled/failed. Audit only.
            case UserEventTypes.UpdateEmailError:
                logger.LogWarning("Email update failed for {UserId}: {Error}", e.Data.UserId,
                    e.Data.Details?.GetValueOrDefault("error"));
                break;

            default:
                logger.LogDebug("Ignoring unhandled user event type {Type}", e.Data.Type);
                break;
        }
    }

    private Task RouteByRole(UserEventEnvelope e, CancellationToken ct) => e.Data.Role switch
    {
        UserRoles.Customer => bus.InvokeAsync(new SyncCustomerCommand(e), ct),
        UserRoles.Merchant => bus.InvokeAsync(new SyncMerchantCommand(e), ct),

        // Back-office roles (agent, kyc_checker, ...) are provisioned by this service, not self-registered.
        UserRoles.Agent or "risk_officer" or "operations_manager" or "kyc_checker" or "support_agent"
            => Skip(e),

        _ => throw new InvalidEventException($"Event {e.EventId} has unknown role '{e.Data.Role}'.")
    };

    private Task Skip(UserEventEnvelope e)
    {
        logger.LogDebug("No profile sync for role {Role} ({Type})", e.Data.Role, e.Data.Type);
        return Task.CompletedTask;
    }
}