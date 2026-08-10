using BuildingBlocks.Authorization;
using BuildingBlocks.EFCore;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Identity.Data.Seed;

using System.Linq;

public class IdentityDataSeeder : IDataSeeder
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    private readonly IdentityContext _identityContext;
    private readonly AdminOptions _adminOptions;

    public IdentityDataSeeder(
        UserManager<User> userManager,
        RoleManager<Role> roleManager,
        IdentityContext identityContext,
        IOptions<AdminOptions> adminOptions
    )
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _identityContext = identityContext;
        _adminOptions = adminOptions.Value;
    }

    public async Task SeedAllAsync()
    {
        IEnumerable<string> pendingMigrations = await _identityContext.Database.GetPendingMigrationsAsync();

        if (!pendingMigrations.Any())
        {
            await SeedRoles();
            await SeedAdminUser();
            await SeedUsers();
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
}