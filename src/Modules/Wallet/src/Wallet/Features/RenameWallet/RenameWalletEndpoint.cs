using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wolverine;

namespace Wallet.Wallet.Features.RenameWallet;

public sealed record RenameWalletRequest(Guid WalletId, string NewName);

public sealed record RenameWalletCommand(Guid WalletId, string NewName);

public sealed record RenameWalletResponse(Guid WalletId, string Name);

public sealed class RenameWalletEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        WalletRouteGroup.Map(builder).MapPatch("/rename", async (
                [AsParameters] RenameWalletRequest request,
                IValidator<RenameWalletRequest> validator,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                ValidationResult validationResult = await validator.ValidateAsync(request, ct);

                if (!validationResult.IsValid)
                    return Results.ValidationProblem(validationResult.ToDictionary());

                RenameWalletCommand command = new(WalletId: request.WalletId, NewName: request.NewName);

                Result<RenameWalletResponse> result = await bus.InvokeAsync<Result<RenameWalletResponse>>(command, ct);

                return result.Match(
                    onSuccess: response => Results.Created($"/api/wallets/{response.WalletId}", response),
                    onFailure: ErrorHttpExtensions.ToProblem);
            })
            .RequireAuthorization(AppPolicies.ActiveUserOnly)
            .WithName("RenameWallet")
            .WithSummary("Rename a wallet")
            .Produces<RenameWalletResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return builder;
    }
}

public sealed class RenameWalletRequestValidator : AbstractValidator<RenameWalletRequest>
{
    public RenameWalletRequestValidator()
    {
        RuleFor(x => x.WalletId).NotEmpty()
            .WithMessage("WalletId is required");

        RuleFor(x => x.NewName).NotEmpty()
            .MaximumLength(100)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("NewName is required");
    }
}