using BuildingBlocks.Web;
using Identity.Data;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Identity.Features.RegisteringNewUser;

// public record RegisterNewUser();

public record RegisterNewUserRequestDto(string FirstName, string LastName, string Username, string Email);


public record RegisterNewUserResponseDto(Guid Id, string FirstName, string LastName, string Username, string Email);


public sealed class RegisterNewUserEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPost("/identity/register-user", async (
                RegisterNewUserRequestDto request,
                IdentityContext dbContext,
                CancellationToken cancellationToken) =>
            {
                User user = new()
                {
                    Id = Guid.CreateVersion7(),
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Username = request.Username,
                    Email = request.Email,
                };

                dbContext.Users.Add(user);
                await dbContext.SaveChangesAsync(cancellationToken);

                RegisterNewUserResponseDto response = new RegisterNewUserResponseDto(
                    user.Id,
                    user.FirstName,
                    user.LastName,
                    user.Username,
                    user.Email);

                return TypedResults.Ok(response);
            })
            .WithName("RegisterUser")
            .WithSummary("Register User")
            .WithDescription("Register User");

        return builder;
    }
}