using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.ModelConfigurations;

public sealed class MerchantConfiguration : UserProfileConfiguration<Merchant>
{
    public override void Configure(EntityTypeBuilder<Merchant> builder)
    {
        builder.ToTable("merchants");

        base.Configure(builder);

        builder.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
        
        builder.Property(x => x.PanNumber).HasMaxLength(50).IsRequired();
        
        builder.Property(x => x.BusinessType).HasConversion<string>().HasMaxLength(50).IsRequired();

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
    }
}