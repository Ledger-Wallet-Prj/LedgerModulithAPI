namespace BuildingBlocks.Authorization;

public static class AppRoles
{
    // ---------- External Actors ----------

    /// <summary>Standard wallet account holder.</summary>
    public const string Customer = nameof(Customer);

    /// <summary>Physical cash point / retail outlet with a float account.</summary>
    public const string Agent = nameof(Agent);

    /// <summary>Commercial business account receiving QR/link payments.</summary>
    public const string Merchant = nameof(Merchant);

    // ---------- Internal Staff ----------

    /// <summary>Super-user: system config, API clients, internal accounts.</summary>
    public const string SystemAdmin = nameof(SystemAdmin);

    /// <summary>Customer service, read-only lookup access.</summary>
    public const string SupportAgent = nameof(SupportAgent);

    /// <summary>Configures transfer caps, fee structures, system limits.</summary>
    public const string OperationsManager = nameof(OperationsManager);

    /// <summary>Inspects KYC documents and updates KYC status.</summary>
    public const string KycChecker = nameof(KycChecker);

    /// <summary>Compliance staff: reviews flagged transactions, freezes accounts.</summary>
    public const string RiskOfficer = nameof(RiskOfficer);

    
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