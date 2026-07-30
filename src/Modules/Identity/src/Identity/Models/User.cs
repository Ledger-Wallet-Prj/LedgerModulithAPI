using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public sealed record User : Entity<Guid>
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Username { get; set; }
    public required string Email { get; set; }
}