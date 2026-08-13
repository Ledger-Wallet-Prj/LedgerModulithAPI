using BuildingBlocks.Authorization;
using BuildingBlocks.EFCore;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace Identity.Data.Seed;

using System.Linq;

public class IdentityDataSeeder : IDataSeeder
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    private readonly IdentityContext _identityContext;
    private readonly AdminOptions _adminOptions;
    private readonly IOpenIddictApplicationManager _appManager;   

    public IdentityDataSeeder(
        UserManager<User> userManager,
        RoleManager<Role> roleManager,
        IdentityContext identityContext,
        IOptions<AdminOptions> adminOptions,
        IOpenIddictApplicationManager appManager
    )
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _identityContext = identityContext;
        _adminOptions = adminOptions.Value;
        _appManager = appManager;
    }

    public async Task SeedAllAsync()
    {
        IEnumerable<string> pendingMigrations = await _identityContext.Database.GetPendingMigrationsAsync();

        if (!pendingMigrations.Any())
        {
            await SeedRoles();
            await SeedAdminUser();
            await SeedUsers();
            await SeedOpenIddictApplications();
        }
    }

    private async Task SeedRoles()
    {
        // Seeds every role from the authorization matrix
        // Customer, Agent, Merchant, SystemAdmin, SupportAgent, OperationsManager, KycChecker, RiskOfficer
        foreach (string roleName in AppRoles.All)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
                await _roleManager.CreateAsync(new Role { Name = roleName });
        }
    }

    private async Task SeedAdminUser()
    {
        User? existingUser = await _userManager.FindByNameAsync(_adminOptions.UserName);
        
        if (existingUser != null) 
            return;

        User admin = new()
        {
            Id = Guid.CreateVersion7(),
            FirstName = _adminOptions.FirstName,
            LastName = _adminOptions.LastName,
            UserName = _adminOptions.UserName,
            Email = _adminOptions.Email,
            SecurityStamp = Guid.NewGuid().ToString()
        };
        
        IdentityResult result = await _userManager.CreateAsync(admin, _adminOptions.Password);

        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(x => x.Description)));
        
        await _userManager.AddToRoleAsync(admin, AppRoles.SystemAdmin);
    }

    private async Task SeedUsers()
    {
        if (await _userManager.FindByNameAsync("samh") == null)
        {
            IdentityResult result = await _userManager.CreateAsync(InitialData.Users.First(), "User@1234");
            if (result.Succeeded)
                await _userManager.AddToRoleAsync(InitialData.Users.First(), AppRoles.Customer);
        }

        if (await _userManager.FindByNameAsync("samh2") == null)
        {
            IdentityResult result = await _userManager.CreateAsync(InitialData.Users.Last(), "User@1234");
            if (result.Succeeded)
                await _userManager.AddToRoleAsync(InitialData.Users.Last(), AppRoles.Customer);
        }
    }
    
    public async Task SeedOpenIddictApplications()
    {
        if (await _appManager.FindByClientIdAsync("ledger_api_client") is null)
        {
            await _appManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "ledger_api_client",
                ClientSecret = "secret", // move to config/secret store for real deployments
                DisplayName = "Ledger API Client",
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.GrantTypes.Password,
                    OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                    OpenIddictConstants.Permissions.Scopes.Email,
                    OpenIddictConstants.Permissions.Scopes.Profile,
                    OpenIddictConstants.Permissions.Scopes.Roles,
                    OpenIddictConstants.Permissions.Prefixes.Scope + "identity_api",
                    OpenIddictConstants.Permissions.Prefixes.Scope + "wallet_api",
                    OpenIddictConstants.Permissions.Prefixes.Scope + "ledger_modular_monolith",
                }
            });
        }
        
        if (await _appManager.FindByClientIdAsync("wallet_resource") is null)
        {
            await _appManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "wallet_resource",
                ClientSecret = "wallet_secret",
                DisplayName = "Wallet Resource Server",
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Introspection
                }
            });
        }
    }
}