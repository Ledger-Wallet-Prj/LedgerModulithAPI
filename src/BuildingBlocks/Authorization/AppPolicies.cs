namespace BuildingBlocks.Authorization;

public static class AppPolicies
{
    /// <summary>Any authenticated principal, no role/claim requirement.</summary> 
    public const string Authenticated = nameof(Authenticated);
    
    /// <summary>Basic account usage: browsing, recipient lookup.</summary>
    public const string ActiveCustomerOnly = nameof(ActiveCustomerOnly);
 
    /// <summary>Standard P2P transfers & QR pay.</summary>
    public const string CanPerformP2P = nameof(CanPerformP2P);
 
    /// <summary>High-risk transactions: bank transfer, large cash-out.</summary>
    public const string CanPerformBankTransfer = nameof(CanPerformBankTransfer);
 
    /// <summary>Agent cash-in operations.</summary>
    public const string CanAgentCashIn = nameof(CanAgentCashIn);
 
    /// <summary>Merchant settlement to bank.</summary>
    public const string CanSettleMerchantFunds = nameof(CanSettleMerchantFunds);
 
    /// <summary>View customer records (support & compliance).</summary>
    public const string CanViewCustomerData = nameof(CanViewCustomerData);
 
    /// <summary>Freeze/unfreeze wallets & review suspicious activity.</summary>
    /// <summary> Requires MFA to have been used during the session (amr contains "mfa").</summary>
    public const string CanManageWalletLifecycle = nameof(CanManageWalletLifecycle);
}
