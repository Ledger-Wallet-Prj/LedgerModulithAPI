using Identity.Identity.Models.Read;
using Marten;

namespace Identity.Identity.Features.Users;

public sealed record ListUsers(int Skip = 0, int Take = 20);
public sealed record ListUsersResponse(IReadOnlyList<UserReadModel> Items, long Total);
 
public static class ListUsersHandler
{
    public static async Task<ListUsersResponse> Handle(ListUsers query, IQuerySession session, CancellationToken ct)
    {
        int take = Math.Clamp(query.Take, 1, 100);
 
        IReadOnlyList<UserReadModel> items = await session.Query<UserReadModel>()
            .OrderByDescending(x => x.RegisteredAtUtc)
            .Skip(Math.Max(0, query.Skip))
            .Take(take)
            .ToListAsync(ct);
 
        int total = await session.Query<UserReadModel>().CountAsync(ct);
        return new ListUsersResponse(items, total);
    }
}