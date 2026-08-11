namespace Identity.Data.Configurations;

using Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(nameof(User));
        
        builder.Property(u => u.FirstName).HasMaxLength(128).IsRequired();
        builder.Property(u => u.LastName).HasMaxLength(128).IsRequired();
        
        builder.Property(u => u.KycTier).HasConversion<string>().HasMaxLength(32);
        builder.Property(u => u.RiskScore).HasConversion<string>().HasMaxLength(32);

        builder.Property(u => u.Version).IsConcurrencyToken();
    }
}