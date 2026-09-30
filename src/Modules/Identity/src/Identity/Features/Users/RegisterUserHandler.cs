using Identity.Identity.Models.Write;
using Marten;

namespace Identity.Identity.Features.Users;

public sealed record RegisterUserRequest(string Email, string DisplayName);
public sealed record RegisterUser(string Email, string DisplayName);
public sealed record RegisterUserResponse(Guid UserId);

public static class RegisterUserHandler
{
    // IDocumentSession is committed by Wolverine's transactional middleware
    // (AutoApplyTransactions) - do NOT call SaveChangesAsync yourself.
    public static RegisterUserResponse Handle(RegisterUser command, IDocumentSession session)
    {
        Guid id = Guid.CreateVersion7();

        session.Events.StartStream<User>(
            id,
            new UserRegistered(id, command.Email.Trim().ToLowerInvariant(), command.DisplayName.Trim()));

        return new RegisterUserResponse(id);
    }
}
