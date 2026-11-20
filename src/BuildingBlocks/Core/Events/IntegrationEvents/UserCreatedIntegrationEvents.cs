namespace BuildingBlocks.Core.Events.IntegrationEvents;

/// <param name="CustomerId">Identity profile id.</param>
public sealed record CustomerCreated(Guid CustomerId, DateTimeOffset OccurredAt);

/// <param name="MerchantId">Identity profile id.</param>
public sealed record MerchantCreated(Guid MerchantId, DateTimeOffset OccurredAt);