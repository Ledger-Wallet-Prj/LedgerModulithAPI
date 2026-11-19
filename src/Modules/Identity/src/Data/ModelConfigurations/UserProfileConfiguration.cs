using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.ModelConfigurations;

public abstract class UserProfileConfiguration<T> : IEntityTypeConfiguration<T> where T : UserProfile
{
    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.KeycloakSubject).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.KeycloakSubject).IsUnique();

        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();

        builder.Property(x => x.Email).HasMaxLength(255).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();

        builder.Property(x => x.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.PhoneNumber).IsUnique();

        builder.OwnsOne(x => x.Address, address =>
        {
            address.Property(x => x.Street).HasColumnName("address_street").HasMaxLength(200);
            address.Property(x => x.Locality).HasColumnName("address_locality").HasMaxLength(100);
            address.Property(x => x.PostalCode).HasColumnName("address_postal_code").HasMaxLength(20);
            address.Property(x => x.Region).HasColumnName("address_region").HasMaxLength(100);
            address.Property(x => x.Country).HasColumnName("address_country").HasMaxLength(100);
        });

        builder.Navigation(x => x.Address).IsRequired(false);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);

        builder.Property(x => x.Version).IsRequired().IsConcurrencyToken();
    }
}