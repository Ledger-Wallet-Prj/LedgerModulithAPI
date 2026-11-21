using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wallet.Wallet.Models.Write;
using Wolverine;

namespace Wallet.Wallet.Features.CreateWallet;

public sealed record CreateWalletRequest(
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name);

public sealed record CreateWalletCommand(
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name);

public sealed record CreateWalletResponse(
    Guid WalletId,
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name,
    WalletStatus Status,
    bool IsDefault,
    DateTimeOffset OpenedAt);

public sealed class CreateWalletEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        WalletRouteGroup.Map(builder).MapPost("", async (
                [FromBody] CreateWalletRequest request,
                IValidator<CreateWalletRequest> validator,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                ValidationResult validationResult = await validator.ValidateAsync(request, ct);

                if (!validationResult.IsValid)
                    return Results.ValidationProblem(validationResult.ToDictionary());

                // Todo: take owner Id from identity(current user header, sub...) instead of taking it from request body. 
                CreateWalletCommand command = new(
                    OwnerUserId: request.OwnerUserId,
                    Type: request.Type,
                    Currency: request.Currency,
                    Name: request.Name);

                Result<CreateWalletResponse> result =
                    await bus.InvokeAsync<Result<CreateWalletResponse>>(command, ct);

                return result.Match(
                    onSuccess: response => Results.Created($"/api/wallets/{response.WalletId}", response),
                    onFailure: ErrorHttpExtensions.ToProblem);
            })
            .RequireAuthorization(AppPolicies.Authenticated)
            .WithName("CreateWallet")
            .WithSummary("Create a wallet")
            .Produces<CreateWalletResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return builder;
    }
}