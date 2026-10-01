using JasperFx.Events;
using Ledger.Ledger.Models.Read;
using Ledger.Ledger.Models.Write;
using Marten.Events.Aggregation;

namespace Ledger.Ledger.Projections;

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