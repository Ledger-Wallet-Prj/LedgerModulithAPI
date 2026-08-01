using BuildingBlocks.Core.Model;
using Microsoft.AspNetCore.Identity;

namespace Identity.Identity.Models;

public sealed class UserToken : IdentityUserToken<Guid>, IVersion
{
    public long Version { get; set; }
}