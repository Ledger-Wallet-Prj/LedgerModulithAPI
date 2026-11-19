using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Data.ModelConfigurations;

public sealed class AgentConfiguration : UserProfileConfiguration<Agent>
{
    public override void Configure(EntityTypeBuilder<Agent> builder)
    {
        builder.ToTable("agents");
        
        base.Configure(builder);
        
        builder.Property(x => x.AgentTag).HasMaxLength(50).IsRequired();

        builder.Property(x => x.AgentName).HasMaxLength(150).IsRequired();

        builder.Property(x => x.Tier).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
    }
}