using BuildingBlocks.Authorization;
using FluentValidation;
using LedgerWallet.LedgerWallet.Models.Write;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Persistence;

namespace LedgerWallet.LedgerWallet.Features;

public static class LoadWalletEndpoint
{
    public sealed record LoadWalletCommand(decimal Amount);
    
    [Tags("Wallets")]
    [EndpointSummary("Load wallet")]
    [Authorize(Policy = AppPolicies.Authenticated)]
    [MartenStore(typeof(IWalletStore))]
    [WolverinePatch("/{walletId}/load")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public static Events Patch(LoadWalletCommand command,
        [WriteAggregate("walletId", OnMissing = OnMissing.ProblemDetailsWith404, MissingMessage = "Wallet {0} not found.")]
        Wallet wallet)
    {
        Events events = new();

        WalletCredited walletCredited = new(
            wallet.Id,
            SenderWalletId: Guid.NewGuid(),
            TransactionId: Guid.NewGuid(),
            Amount: command.Amount,
            CreditedAt: DateTimeOffset.UtcNow
        );
        
        events.Add(walletCredited);
     
        return events;
    }
}

public sealed class LoadWalletRequestValidator : AbstractValidator<LoadWalletEndpoint.LoadWalletCommand>
{
    public LoadWalletRequestValidator()
    {
        RuleFor(x => x.Amount)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Amount is required")
            .Must(n => n > 0).WithMessage("Amount must be greater than zero");
    }
}