using Identity.Identity.Events;

namespace Identity.Identity.Models;

public static class CustomerProfileSync
{
    /// <summary>Applies a full Keycloak snapshot. Re-applying the same snapshot changes nothing.</summary>
    public static void ApplyProfile(this Customer c, KeycloakUserSnapshot u, DateTimeOffset at)
    {
        bool changed = false;

        if (!string.IsNullOrWhiteSpace(u.FirstName) && u.FirstName != c.FirstName)
        {
            c.FirstName = u.FirstName;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(u.LastName) && u.LastName != c.LastName)
        {
            c.LastName = u.LastName;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(u.Email))
        {
            string email = u.Email.Trim().ToLowerInvariant();
            if (email != c.Email)
            {
                c.Email = email;
                changed = true;
            }
        }

        if (c.EmailConfirmed != u.EmailVerified)
        {
            c.EmailConfirmed = u.EmailVerified;
            changed = true;
        }

        // A new phone number is unverified until OTP confirms it.
        if (!string.IsNullOrWhiteSpace(u.PhoneNumber) && u.PhoneNumber != c.PhoneNumber)
        {
            c.PhoneNumber = u.PhoneNumber;
            c.PhoneNumberConfirmed = false;
            changed = true;
        }

        // Address is optional: null in the snapshot means the user cleared it.
        string? address = string.IsNullOrWhiteSpace(u.Address) ? null : u.Address.Trim();
        if (address != c.Address)
        {
            c.Address = address;
            changed = true;
        }

        c.IdentitySyncedAt = at;
        if (changed) c.UpdatedAt = DateTimeOffset.UtcNow;
    }
}