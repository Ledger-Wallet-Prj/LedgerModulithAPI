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
        
        builder.Property(x => x.Address).HasMaxLength(300);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);

        builder.Property(u => u.Version).IsRequired().IsConcurrencyToken();
    }
}