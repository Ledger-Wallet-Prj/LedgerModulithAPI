using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.ModelConfigurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.KeycloakSubject).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.KeycloakSubject).IsUnique();

        builder.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.LastName).HasMaxLength(100).IsRequired();

        builder.Property(u => u.Email).HasMaxLength(255).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();

        builder.Property(u => u.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(u => u.PhoneNumber).IsUnique();
        
        // Address - Owned Entity
        builder.OwnsOne(x => x.Address, address =>
        {
            address.Property(x => x.Street).HasColumnName("address_street").HasMaxLength(200);
            address.Property(x => x.Locality).HasColumnName("address_locality").HasMaxLength(100);
            address.Property(x => x.PostalCode).HasColumnName("address_postal_code").HasMaxLength(20);
            address.Property(x => x.Region).HasColumnName("address_region").HasMaxLength(100);
            address.Property(x => x.Country).HasColumnName("address_country").HasMaxLength(100);
        });
        builder.Navigation(x => x.Address).IsRequired(false);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);

        builder.Property(u => u.Version).IsRequired().IsConcurrencyToken();
    }
}