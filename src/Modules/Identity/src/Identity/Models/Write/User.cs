namespace Identity.Identity.Models.Write;

// Events
public sealed record UserRegistered(Guid UserId, string Email, string DisplayName);
public sealed record UserEmailChanged(Guid UserId, string OldEmail, string NewEmail);

// Aggregate
public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    
    public void Apply(UserRegistered e)
    {
        Id = e.UserId;
        Email = e.Email;
        DisplayName = e.DisplayName;
    }

    public void Apply(UserEmailChanged e) => Email = e.NewEmail;
}
