using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.ModelConfigurations;

public sealed class MerchantConfiguration : IEntityTypeConfiguration<Merchant>
{
    public void Configure(EntityTypeBuilder<Merchant> builder)
    {
        builder.ToTable("merchants");

        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.CustomerId).IsUnique();

        builder.HasIndex(x => x.PanNumber).IsUnique();

        builder.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();

        builder.Property(x => x.PanNumber).HasMaxLength(50).IsRequired();

        builder.HasOne(x => x.Customer)
            .WithOne(x => x.Merchant)
            .HasForeignKey<Merchant>(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}