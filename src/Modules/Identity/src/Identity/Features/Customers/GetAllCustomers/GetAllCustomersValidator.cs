using FluentValidation;
using Identity.Identity.Models;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed class GetAllCustomersValidator : AbstractValidator<GetAllCustomersQuery>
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
        "rewardPoints",
        "rewardPoints_desc"
    ];

    public GetAllCustomersValidator()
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
            RuleFor(x => x.Filters!.Locality).MaximumLength(100);
            RuleFor(x => x.Filters!.Region).MaximumLength(100);
            RuleFor(x => x.Filters!.PostalCode).MaximumLength(20);

            RuleFor(x => x.Filters!.Status)
                .Must(status => !status.HasValue || Enum.IsDefined(typeof(CustomerStatus), status.Value))
                .WithMessage("Invalid customer status.");

            RuleFor(x => x.Filters!.MinRewardPoints).GreaterThanOrEqualTo(0)
                .When(x => x.Filters!.MinRewardPoints.HasValue);
            RuleFor(x => x.Filters!.MaxRewardPoints).GreaterThanOrEqualTo(0)
                .When(x => x.Filters!.MaxRewardPoints.HasValue);

            RuleFor(x => x.Filters)
                .Must(filters => !filters!.MinRewardPoints.HasValue ||
                                 !filters.MaxRewardPoints.HasValue ||
                                 filters.MinRewardPoints <= filters.MaxRewardPoints)
                .WithMessage("Minimum reward points cannot exceed maximum reward points.");
        });
    }
}