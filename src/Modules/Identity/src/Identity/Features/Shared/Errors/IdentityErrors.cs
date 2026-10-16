using BuildingBlocks.Core.Result;

namespace Identity.Identity.Features.Shared.Errors;

internal static class IdentityErrors
{
    public static readonly Error CustomerNotFound =
        new("Identity.CustomerNotFound", "Customer was not found.", ErrorType.NotFound);

    public static readonly Error CustomerAlreadyExists =
        new("Identity.CustomerAlreadyExists", "A customer already exists for this identity.", ErrorType.Conflict);

    public static readonly Error MerchantNotFound =
        new("Identity.MerchantNotFound", "Merchant profile was not found.", ErrorType.NotFound);

    public static readonly Error MerchantAlreadyExists =
        new("Identity.MerchantAlreadyExists", "This customer already has a merchant profile.", ErrorType.Conflict);

    public static readonly Error AgentNotFound =
        new("Identity.AgentNotFound", "Agent profile was not found.", ErrorType.NotFound);

    public static readonly Error AgentAlreadyExists =
        new("Identity.AgentAlreadyExists", "This customer already has an agent profile.", ErrorType.Conflict);

    public static readonly Error CustomerNotEligible =
        new("Identity.CustomerNotEligible", "The customer is not eligible for this operation.", ErrorType.Validation);
}