using Duende.IdentityModel;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Validation;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Identity;

namespace Identity.Configurations;

public class ResourceOwnerPasswordValidator : IResourceOwnerPasswordValidator
{
    private readonly SignInManager<User> _signInManager;
    private readonly UserManager<User> _userManager;

    public ResourceOwnerPasswordValidator(SignInManager<User> signInManager, UserManager<User> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }
    
    
    public async Task ValidateAsync(ResourceOwnerPasswordValidationContext context, CancellationToken cancellationToken)
    {
        User? user = await _userManager.FindByNameAsync(context.UserName);
        
        if (user is null)
        {
            context.Result = new GrantValidationResult(TokenRequestErrors.InvalidGrant, "Invalid username or password");
            return;
        }
        
        SignInResult result = await _signInManager.CheckPasswordSignInAsync(user, context.Password, lockoutOnFailure: true);
        
        if (!result.Succeeded)
        {
            context.Result = new GrantValidationResult(TokenRequestErrors.InvalidGrant, "Invalid username or password");
            return;
        }

        context.Result = new GrantValidationResult(
            subject: user.Id.ToString(),
            authenticationMethod: OidcConstants.AuthenticationMethods.Password);
    }
}