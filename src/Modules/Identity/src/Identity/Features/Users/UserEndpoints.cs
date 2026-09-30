using BuildingBlocks.Web;
using Identity.Identity.Exceptions;
using Identity.Identity.Models.Read;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Users;

public sealed class UserEndpoints : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder app)
    {
        // AllowAnonymous only because this is a test API - replace with auth policies
        RouteGroupBuilder group = app.MapGroup("/identity/users").WithTags("Identity: Users").AllowAnonymous();

        // COMMAND -> Postgres event stream
        group.MapPost("/", async (RegisterUserRequest req, IMessageBus bus, CancellationToken ct) =>
            {
                if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.DisplayName))
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["request"] = ["Email and DisplayName are required."]
                    });

                RegisterUserResponse res = await bus.InvokeAsync<RegisterUserResponse>(new RegisterUser(req.Email, req.DisplayName), ct);
                return Results.Accepted($"/identity/users/{res.UserId}", res);
            })
            .WithName("RegisterUser")
            .Produces<RegisterUserResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem();

        // COMMAND
        group.MapPut("/{id:guid}/email", async (Guid id, ChangeUserEmailRequest req, IMessageBus bus, CancellationToken ct) =>
            {
                if (string.IsNullOrWhiteSpace(req.NewEmail))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["newEmail"] = ["Required."] });

                try
                {
                    await bus.InvokeAsync(new ChangeUserEmail(id, req.NewEmail), ct);
                    return Results.Accepted();
                }
                catch (UserNotFoundException)
                {
                    return Results.NotFound();
                }
            })
            .WithName("ChangeUserEmail")
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        // QUERIES -> Postgres read model (inline projection, same transaction as write)
        group.MapGet("/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            {
                UserReadModel? user = await bus.InvokeAsync<UserReadModel?>(new GetUserById(id), ct);
                return user is null ? Results.NotFound() : Results.Ok(user);
            })
            .WithName("GetUserById")
            .Produces<UserReadModel>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/", async (int? skip, int? take, IMessageBus bus, CancellationToken ct) =>
                Results.Ok(await bus.InvokeAsync<ListUsersResponse>(new ListUsers(skip ?? 0, take ?? 20), ct)))
            .WithName("ListUsers")
            .Produces<ListUsersResponse>();

        return app;
    }
}