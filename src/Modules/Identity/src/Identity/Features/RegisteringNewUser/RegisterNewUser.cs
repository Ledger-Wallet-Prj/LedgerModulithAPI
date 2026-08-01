using BuildingBlocks.Core.CQRS.Command;
using BuildingBlocks.Web;
using FluentValidation;
using Identity.Identity.Constants;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace Identity.Identity.Features.RegisteringNewUser;

public record RegisterNewUser(string FirstName, string LastName, string Username, string Email, 
    string Password, string ConfirmPassword) : ICommand<RegisterNewUserResult>;

public record RegisterNewUserResult(Guid Id, string FirstName, string LastName, string Username, string Email);


public record RegisterNewUserRequestDto(string FirstName, string LastName, string Username, string Email,
    string Password, string ConfirmPassword);

public record RegisterNewUserResponseDto(Guid Id, string FirstName, string LastName, string Username, string Email);



public class RegisterNewUserValidator : AbstractValidator<RegisterNewUser>
{
    public RegisterNewUserValidator()
    {
        RuleFor(x => x.Password).NotEmpty().WithMessage("Please enter the password");
        RuleFor(x => x.ConfirmPassword).NotEmpty().WithMessage("Please enter the confirmation password");

        RuleFor(x => x).Custom((x, context) =>
        {
            if (x.Password != x.ConfirmPassword)
            {
                context.AddFailure(nameof(x.Password), "Passwords should match");
            }
        });

        RuleFor(x => x.Username).NotEmpty().WithMessage("Please enter the username");
        RuleFor(x => x.FirstName).NotEmpty().WithMessage("Please enter the first name");
        RuleFor(x => x.LastName).NotEmpty().WithMessage("Please enter the last name");
        RuleFor(x => x.Email).NotEmpty().WithMessage("Please enter the last email")
            .EmailAddress().WithMessage("A valid email is required");
    }
}

public sealed class RegisterNewUserEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPost("/identity/register-user", async (
                RegisterNewUserRequestDto request,
                RegisterNewUserHandler handler,
                CancellationToken cancellationToken) =>
            {
                RegisterNewUser command = new (
                    request.FirstName,
                    request.LastName,
                    request.Username,
                    request.Email,
                    request.Password,
                    request.ConfirmPassword);

                RegisterNewUserResult result = await handler.HandleAsync(command, cancellationToken);

                RegisterNewUserResponseDto response = new(
                    result.Id,
                    result.FirstName,
                    result.LastName,
                    result.Username,
                    result.Email);
   
                return TypedResults.Ok(response);
            })
            .WithName("RegisterUser")
            .WithSummary("Register User")
            .WithDescription("Register User")
            .WithTags("Identity");

        return builder;
    }
}


internal class RegisterNewUserHandler : ICommandHandler<RegisterNewUser, RegisterNewUserResult>
{
    private readonly UserManager<User> _userManager;

    public RegisterNewUserHandler(UserManager<User> userManager)
    {
        _userManager = userManager;
    }
    
    public async Task<RegisterNewUserResult> HandleAsync(RegisterNewUser command, CancellationToken cancellationToken = default)
    {
        
        User applicationUser = new()
        {
            FirstName = command.FirstName,
            LastName = command.LastName,
            UserName = command.Username,
            Email = command.Email
        };
        
        IdentityResult identityResult = await _userManager.CreateAsync(applicationUser, command.Password);
        if (identityResult.Succeeded == false)
            throw new Exception(string.Join(',', identityResult.Errors.Select(e => e.Description)));
        
        IdentityResult roleResult = await _userManager.AddToRoleAsync(applicationUser, IdentityConstant.Role.User);
        if (roleResult.Succeeded == false)
            throw new Exception(string.Join(',', roleResult.Errors.Select(e => e.Description)));
        
        return new RegisterNewUserResult(applicationUser.Id, applicationUser.FirstName, applicationUser.LastName,
            applicationUser.UserName, applicationUser.Email);
    }
}