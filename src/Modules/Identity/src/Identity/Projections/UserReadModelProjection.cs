using Identity.Identity.Models.Read;
using Identity.Identity.Models.Write;
using JasperFx.Events;
using Marten.Events.Aggregation;

namespace Identity.Identity.Projections;

public sealed class UserReadModelProjection : SingleStreamProjection<UserReadModel, Guid>
{
    public static UserReadModel Create(IEvent<UserRegistered> e) => new()
    {
        Id = e.Data.UserId,
        Email = e.Data.Email,
        DisplayName = e.Data.DisplayName,
        RegisteredAtUtc = e.Timestamp.UtcDateTime,
        UpdatedAtUtc = e.Timestamp.UtcDateTime
    };
 
    public static void Apply(IEvent<UserEmailChanged> e, UserReadModel model)
    {
        model.Email = e.Data.NewEmail;
        model.UpdatedAtUtc = e.Timestamp.UtcDateTime;
    }
}