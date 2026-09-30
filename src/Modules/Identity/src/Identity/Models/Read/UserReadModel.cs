namespace Identity.Identity.Models.Read;

public sealed class UserReadModel
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime RegisteredAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}