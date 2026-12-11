using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Security;
using FluentValidation;
using LedgerWallet.LedgerWallet.Models.Write;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Persistence;

namespace LedgerWallet.LedgerWallet.Features;

public static class RenameWalletEndpoint
{
    public sealed record RenameWalletCommand(string NewName);

    public static async Task<ProblemDetails> Validate(Wallet wallet, ICurrentUserProvider currentUserProvider, CancellationToken ct)
    {
        Guid? userId = await currentUserProvider.GetCurrentUserIdAsync(ct);
        
        if (userId is null || !wallet.IsOwnedBy(userId.Value))
            return new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = $"Wallet {wallet.Id} not found."
            };

        if (wallet.IsClosed)
            return new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Wallet is closed",
                Detail = "A closed wallet cannot be modified."
            };

        if (!wallet.IsUserRenamable)
            return new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Wallet cannot be renamed",
                Detail = "This wallet type cannot be renamed."
            };

        return WolverineContinue.NoProblems;
    }
    
    [Tags("Wallets")]
    [EndpointSummary("Rename the wallet")]
    [Authorize(Policy = AppPolicies.Authenticated)]
    [MartenStore(typeof(IWalletStore))]
    [WolverinePatch("/{walletId}/rename")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public static Events Patch(RenameWalletCommand command,
        [WriteAggregate("walletId", OnMissing = OnMissing.ProblemDetailsWith404, MissingMessage = "Wallet {0} not found.")]
        Wallet wallet)
    {
        Events events = new();
        
        string newName = command.NewName.Trim();
        
        if (!string.Equals(wallet.Name, newName, StringComparison.Ordinal))
            events.Add(new WalletRenamed(wallet.Id, newName));
        
        return events;
    }
}

public sealed class RenameWalletRequestValidator : AbstractValidator<RenameWalletEndpoint.RenameWalletCommand>
{
    public RenameWalletRequestValidator()
    {
        RuleFor(x => x.NewName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("NewName is required")
            .Must(n => n.Trim().Length <= 100).WithMessage("Name cannot exceed 100 characters.")
            .Must(n => !n.Any(char.IsControl)).WithMessage("Name contains invalid characters.");
    }
}