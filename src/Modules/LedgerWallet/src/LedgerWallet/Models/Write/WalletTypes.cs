namespace LedgerWallet.LedgerWallet.Models.Write;

public enum WalletType
{
    Personal,
    Savings,
    Business,
    MerchantSettlement,
    Float,
    System
}

public enum WalletStatus
{
    Active,
    Frozen,
    Closed
}


public static class WalletCurrency
{
    public const string NPR = nameof(NPR);
    public const string EUR = nameof(EUR);
    public const string USD = nameof(USD);
}