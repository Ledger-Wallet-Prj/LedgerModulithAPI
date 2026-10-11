namespace Wallet.Wallet.Features.GetAllWalletsForOwnerId;

public sealed record GetAllWalletsForOwnerIdQuery(Guid OwnerUserId, int Page = 1, int PageSize = 20);