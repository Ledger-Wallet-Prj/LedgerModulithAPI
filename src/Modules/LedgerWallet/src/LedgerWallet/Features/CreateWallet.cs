using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Security;
using FluentValidation;
using LedgerWallet.LedgerWallet.Models.Write;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;

namespace LedgerWallet.LedgerWallet.Features;

public static class CreateWalletEndpoint
{
    public sealed record CreateWalletCommand(WalletType Type, string Currency, string Name);

    [Tags("Wallets")]
    [EndpointSummary("Create a new wallet")]
    [Authorize(Policy = AppPolicies.Authenticated)]
    [MartenStore(typeof(IWalletStore))]
    [WolverinePost("")]
    [ProducesResponseType(typeof(CreationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public static async Task<(CreationResponse, IStartStream)> Post(
        CreateWalletCommand command,
        ICurrentUserProvider currentUser,
        CancellationToken ct)
    {
        Guid ownerUserId = await currentUser.GetCurrentUserIdAsync(ct)
                           ?? throw new UnauthorizedAccessException("User not authenticated!");

        Guid walletId = Guid.NewGuid();

        WalletOpened opened = new WalletOpened(
            WalletId: walletId,
            OwnerUserId: ownerUserId,
            Type: command.Type,
            Currency: command.Currency,
            Name: command.Name.Trim(),
            IsDefault: false,
            Balance: 0,
            OpenedAt: DateTimeOffset.UtcNow);

        IStartStream start = MartenOps.StartStream<Wallet>(walletId, opened);

        return (new CreationResponse($"/api/wallets/{walletId}"), start);
    }
}

public sealed class CreateWalletRequestValidator : AbstractValidator<CreateWalletEndpoint.CreateWalletCommand>
{
    public CreateWalletRequestValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Wallet name is required")
            .Must(n => n.Trim().Length <= 100).WithMessage("Name cannot exceed 100 characters.")
            .Must(n => !n.Any(char.IsControl)).WithMessage("Name contains invalid characters.");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a three-letter uppercase currency code.");

        RuleFor(x => x.Type).IsInEnum();
    }
}