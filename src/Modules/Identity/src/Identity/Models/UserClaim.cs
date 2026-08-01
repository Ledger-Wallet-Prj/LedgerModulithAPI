namespace Identity.Identity.Models;

using BuildingBlocks.Core.Model;
using Microsoft.AspNetCore.Identity;

public sealed class UserClaim : IdentityUserClaim<Guid>, IVersion
{
    public long Version { get; set; }
}