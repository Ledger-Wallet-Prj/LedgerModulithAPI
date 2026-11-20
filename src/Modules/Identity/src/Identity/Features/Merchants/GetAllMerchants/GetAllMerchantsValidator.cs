using FluentValidation;
using Identity.Identity.Models;

namespace Identity.Identity.Features.Merchants.GetAllMerchants;

public sealed class GetAllMerchantsValidator : AbstractValidator<GetAllMerchantsQuery>
{
    private static readonly string[] AllowedSortOrders =
    [
        "createdAt",
        "createdAt_desc",
        "firstName",
        "firstName_desc",
        "lastName",
        "lastName_desc",
        "email",
        "email_desc",
        "companyName",
        "companyName_desc",
        "status",
        "status_desc"
    ];

    public GetAllMerchantsValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.SortOrder)
            .Must(sort => sort is null || AllowedSortOrders.Contains(sort))
            .WithMessage("Invalid sort order.");

        RuleFor(x => x.Filters).NotNull();

        When(x => x.Filters is not null, () =>
        {
            RuleFor(x => x.Filters!.Email).MaximumLength(254);
            RuleFor(x => x.Filters!.PhoneNumber).MaximumLength(30);
            RuleFor(x => x.Filters!.FirstName).MaximumLength(100);
            RuleFor(x => x.Filters!.LastName).MaximumLength(100);
            RuleFor(x => x.Filters!.CompanyName).MaximumLength(200);
            RuleFor(x => x.Filters!.PanNumber).MaximumLength(50);

            RuleFor(x => x.Filters!.Street).MaximumLength(200);
            RuleFor(x => x.Filters!.Locality).MaximumLength(100);
            RuleFor(x => x.Filters!.Region).MaximumLength(100);
            RuleFor(x => x.Filters!.PostalCode).MaximumLength(20);
            RuleFor(x => x.Filters!.Country).MaximumLength(100);

            RuleFor(x => x.Filters!.Status)
                .Must(status => !status.HasValue || Enum.IsDefined(typeof(MerchantStatus), status.Value))
                .WithMessage("Invalid merchant status.");

            RuleFor(x => x.Filters!.BusinessType)
                .Must(type => !type.HasValue || Enum.IsDefined(typeof(BusinessType), type.Value))
                .WithMessage("Invalid business type.");
        });
    }
}