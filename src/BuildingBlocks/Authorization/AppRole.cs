namespace BuildingBlocks.Authorization;

public static class AppRoles
{
    // ---------- External Actors ----------

    /// <summary>Standard wallet account holder.</summary>
    public const string Customer = "customer";

    /// <summary>Physical cash point / retail outlet with a float account.</summary>
    public const string Agent = "agent";

    /// <summary>Commercial business account receiving QR/link payments.</summary>
    public const string Merchant = "merchant";

    // ---------- Internal Staff ----------

    /// <summary>Super-user: system config, API clients, internal accounts.</summary>
    public const string SystemAdmin = "system_admin";

    /// <summary>Customer service, read-only lookup access.</summary>
    public const string SupportAgent = "support_agent";

    /// <summary>Configures transfer caps, fee structures, system limits.</summary>
    public const string OperationsManager = "operations_manager";

    /// <summary>Inspects KYC documents and updates KYC status.</summary>
    public const string KycChecker = "kyc_checker";

    /// <summary>Compliance staff: reviews flagged transactions, freezes accounts.</summary>
    public const string RiskOfficer = "risk_officer";

    
    /// <summary>All roles, for seeding / iteration.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Customer, Agent, Merchant,
        SystemAdmin, SupportAgent, OperationsManager, KycChecker, RiskOfficer
    ];

    public static readonly IReadOnlyList<string> ExternalActors = [Customer, Agent, Merchant];

    public static readonly IReadOnlyList<string> InternalStaff =
        [SystemAdmin, SupportAgent, OperationsManager, KycChecker, RiskOfficer];
}