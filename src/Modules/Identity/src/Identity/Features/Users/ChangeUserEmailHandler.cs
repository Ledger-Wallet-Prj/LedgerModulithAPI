using Identity.Identity.Exceptions;
using Identity.Identity.Models.Write;
using JasperFx.Events;
using Marten;

namespace Identity.Identity.Features.Users;

public sealed record ChangeUserEmailRequest(string NewEmail);
public sealed record ChangeUserEmail(Guid UserId, string NewEmail);

public static class ChangeUserEmailHandler
{
    public static async Task Handle(ChangeUserEmail command, IDocumentSession session, CancellationToken ct)
    {
        // Loads + rebuilds the aggregate and enforces optimistic concurrency on save
        IEventStream<User> stream = await session.Events.FetchForWriting<User>(command.UserId, ct);

        if (stream.Aggregate is null)
            throw new UserNotFoundException(command.UserId);

        string newEmail = command.NewEmail.Trim().ToLowerInvariant();
        if (stream.Aggregate.Email == newEmail) return; // no-op, no event

        stream.AppendOne(new UserEmailChanged(command.UserId, stream.Aggregate.Email, newEmail));
    }
}
