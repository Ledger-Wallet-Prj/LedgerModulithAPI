using FluentValidation;

namespace Wallet.Wallet.Features.CreateWallet;

public sealed class CreateWalletRequestValidator : AbstractValidator<CreateWalletRequest>
{
    public CreateWalletRequestValidator()
    {
        RuleFor(x => x.OwnerUserId).NotEmpty();

        RuleFor(x => x.Name).NotEmpty()
            .MaximumLength(100)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Wallet name is required.");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a three-letter uppercase currency code.");

        RuleFor(x => x.Type).IsInEnum();
    }
}