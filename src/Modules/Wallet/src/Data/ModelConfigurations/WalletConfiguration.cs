// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
// using Wallet.Wallet.Models;
//
// namespace Wallet.Data.ModelConfigurations;
//
// public sealed class WalletConfiguration : IEntityTypeConfiguration<WalletEntity>
// {
//     public void Configure(EntityTypeBuilder<WalletEntity> builder)
//     {
//         builder.ToTable("wallets");
//
//         builder.HasKey(w => w.Id);
//
//         builder.Property(w => w.Currency).HasMaxLength(3).IsRequired();
//         builder.Property(w => w.WalletType).HasConversion<string>().HasMaxLength(32).IsRequired();
//         builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
//         builder.Property(w => w.Tier).HasConversion<string>().HasMaxLength(32).IsRequired();
//
//         builder.HasIndex(w => w.CustomerId);
//
//         // One personal wallet per customer per currency.
//         builder.HasIndex(w => new { w.CustomerId, w.WalletType, w.Currency }).IsUnique();
//
//         builder.HasIndex(w => w.LedgerAccountId).IsUnique();
//
//         builder.Property(x => x.CreatedAt).IsRequired();
//         builder.Property(x => x.UpdatedAt).IsRequired(false);
//
//         builder.Property(u => u.Version).IsRequired().IsConcurrencyToken();
//     }
// }