namespace Ledger.Ledger.Exceptions;

public sealed class UserNotFoundException(Guid userId)
    : Exception($"User '{userId}' was not found.")
{
    public Guid UserId { get; } = userId;
}