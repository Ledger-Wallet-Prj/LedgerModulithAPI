using Identity.Identity.Models.Read;
using Marten;

namespace Identity.Identity.Features.Users;

public sealed record GetUserById(Guid UserId);
 
public static class GetUserByIdHandler
{
    public static async Task<UserReadModel?> Handle(GetUserById query, IQuerySession session, CancellationToken ct)
        => await session.LoadAsync<UserReadModel>(query.UserId, ct);
}