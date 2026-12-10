using LedgerWallet.LedgerWallet.Models.Write;

namespace LedgerWallet.LedgerWallet.Models.Read;

public sealed class WalletReadModel
{
    public Guid Id { get; set; }
    
    public Guid OwnerUserId { get; set; }
    
    public WalletType Type { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    
    public WalletStatus Status { get; set; }
    public bool IsDefault { get; set; }
    public int KycLevel { get; set; }
    
    public decimal Balance { get; set; }
    
    public DateTimeOffset OpenedAt { get; set; }
}