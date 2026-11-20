using FluentValidation;
using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Features.GetAllWallets;

public sealed class GetAllWalletsValidator
    : AbstractValidator<GetAllWalletsQuery>
{
    private static readonly string[] AllowedSortOrders =
    [
        "openedAt",
        "openedAt_desc",
        "name",
        "name_desc",
        "currency",
        "currency_desc",
        "balance",
        "balance_desc"
    ];

    public GetAllWalletsValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.SortOrder)
            .Must(sort => sort is null || AllowedSortOrders.Contains(sort))
            .WithMessage("Invalid sort order.");

        RuleFor(x => x.Filters).NotNull();

        When(x => x.Filters is not null, () =>
        {
            RuleFor(x => x.Filters!.Name).MaximumLength(100);

            RuleFor(x => x.Filters!.Currency)
                .Must(currency => currency is null || new[] { "NPR", "EUR", "USD" }.Contains(currency.Trim().ToUpper()))
                .WithMessage("Invalid wallet currency.");

            RuleFor(x => x.Filters!.KycLevel).GreaterThanOrEqualTo(0)
                .When(x => x.Filters!.KycLevel.HasValue);

            RuleFor(x => x.Filters!.MinBalance).GreaterThanOrEqualTo(0)
                .When(x => x.Filters!.MinBalance.HasValue);

            RuleFor(x => x.Filters!.MaxBalance).GreaterThanOrEqualTo(0)
                .When(x => x.Filters!.MaxBalance.HasValue);

            RuleFor(x => x.Filters)
                .Must(filters =>
                    !filters!.MinBalance.HasValue ||
                    !filters.MaxBalance.HasValue ||
                    filters.MinBalance <= filters.MaxBalance)
                .WithMessage("Minimum balance cannot exceed maximum balance.");

            RuleFor(x => x.Filters!.Status)
                .Must(status => !status.HasValue || Enum.IsDefined(typeof(WalletStatus), status.Value))
                .WithMessage("Invalid wallet status.");

            RuleFor(x => x.Filters!.OwnerUserId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("Invalid owner user ID.");
        });
    }
}