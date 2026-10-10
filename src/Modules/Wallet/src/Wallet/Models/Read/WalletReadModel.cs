using Wallet.Wallet.Models.Write;

namespace Wallet.Wallet.Models.Read;

public sealed class WalletReadModel
{
    public Guid Id { get; set; }
    
    public Guid OwnerUserId { get; set; }
    public Guid? OwnerMerchantId { get; set; }
    
    public WalletType Type { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    
    public WalletStatus Status { get; set; }
    public bool IsDefault { get; set; }
    public int KycLevel { get; set; }
    
    public long Balance { get; set; } // ledger balance
    
    public DateTimeOffset OpenedAt { get; set; }
}