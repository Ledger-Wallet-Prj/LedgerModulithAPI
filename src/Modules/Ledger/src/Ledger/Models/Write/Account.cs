namespace Ledger.Ledger.Models.Write;

// Events
public sealed record CustomerRegistered(Guid Id, string FirstName, string LastName, string PhoneNumber, string Email);
public sealed record PhoneVerified(Guid Id,  string PhoneNumber);
public sealed record EmailVerified(Guid Id, string Email);
public sealed record ProfileUpdated(Guid Id, string FirstName, string LastName, string PhoneNumber, string Email);
public sealed record CustomerSuspended(Guid Id, string SuspendedReason);
public sealed record CustomerReactivated(Guid Id, string ReactivatedReason);
public sealed record CustomerClosed(Guid Id, string ClosedReason);

// Aggregates
public sealed class CustomerAccount
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public bool EmailConfirmed { get; private set; }
    public string PhoneNumber { get; private set; } = string.Empty;
    public bool PhoneNumberConfirmed { get; private set; }
    public CustomerAccountStatus Status { get; private set; }
    
    public void Apply(CustomerRegistered @event)
    {
        Id = @event.Id;
        FirstName = @event.FirstName;
        LastName = @event.LastName;
        PhoneNumber = @event.PhoneNumber;
        Email = @event.Email;
        Status = CustomerAccountStatus.Active;
    }

    public void Apply(PhoneVerified @event) => PhoneNumberConfirmed = true;
    public void Apply(EmailVerified @event) => EmailConfirmed = true;

    public void Apply(ProfileUpdated @event)
    {
        FirstName = @event.FirstName;
        LastName = @event.LastName;
        Email = @event.Email;
        PhoneNumber = @event.PhoneNumber;
    }
    
    public void Apply(CustomerSuspended @event) => Status = CustomerAccountStatus.Suspended;
    public void Apply(CustomerReactivated @event) => Status = CustomerAccountStatus.Closed;
    public void Apply(CustomerClosed @event) => Status = CustomerAccountStatus.Closed;
}


public enum CustomerAccountStatus
{
    Active,
    Suspended,
    Closed,
}