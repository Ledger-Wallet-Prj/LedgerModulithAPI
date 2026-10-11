using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.ModelConfigurations;

public sealed class AgentConfiguration : IEntityTypeConfiguration<Agent>
{
    public void Configure(EntityTypeBuilder<Agent> builder)
    {
        builder.ToTable("agents");
        
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.CustomerId).IsUnique();

        builder.HasIndex(x => x.AgentTag).IsUnique();

        builder.Property(x => x.AgentTag).HasMaxLength(50).IsRequired();

        builder.Property(x => x.AgentName).HasMaxLength(200).IsRequired();

        builder.HasOne(x => x.Customer)
            .WithOne(x => x.Agent)
            .HasForeignKey<Agent>(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}