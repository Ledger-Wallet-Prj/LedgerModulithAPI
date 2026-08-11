using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.Configurations;

public sealed class UserDeviceConfiguration : IEntityTypeConfiguration<UserDevice>
{
    public void Configure(EntityTypeBuilder<UserDevice> builder)
    {
        builder.ToTable(nameof(UserDevice));
        
        builder.HasKey(d => d.Id);
        
        builder.Property(d => d.DeviceId).HasMaxLength(128).IsRequired();
        
        builder.HasIndex(d => new { d.UserId, d.DeviceId }).IsUnique();
        
        builder.HasOne(d => d.User)
            .WithMany(u => u.Devices)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.Property(r => r.Version).IsConcurrencyToken();
    }
}