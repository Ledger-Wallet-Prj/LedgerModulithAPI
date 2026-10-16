using FluentValidation;
using Identity.Identity.Models;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed class GetAllCustomersRequestValidator : AbstractValidator<GetAllCustomersQuery>
{
    public GetAllCustomersRequestValidator()
    {
        RuleFor(x => x.Address).MaximumLength(200);

        RuleFor(x => x.Status)
            .Must(status => !status.HasValue || Enum.IsDefined(typeof(CustomerStatus), status.Value))
            .WithMessage("Invalid customer status.");
    }
}