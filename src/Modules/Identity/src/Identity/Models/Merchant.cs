using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public sealed class Merchant : IConcurrencyEntity, ICreatedEntity, IModifiedEntity
{
    public Guid Id { get; set; }

    // One merchant profile belongs to one customer
    // public Guid CustomerId { get; set; }
    // public Customer Customer { get; set; } = null!;

    public string CompanyName { get; set; } = string.Empty;
    public string PanNumber { get; set; } = string.Empty;
    public BusinessType BusinessType { get; set; }

    public MerchantStatus Status { get; set; } = MerchantStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public long Version { get; set; }
}

public enum MerchantStatus
{
    Pending,
    Active,
    Suspended,
    Rejected,
    Closed
}

public enum BusinessType
{
    Pharmacy,
    Agriculture,
    Grocery,
    TechnologyStore,
    Electronics,
    Clothing,
    Restaurant,
    FoodAndBeverage,
    Healthcare,
    Education,
    Construction,
    Automotive,
    BeautyAndPersonalCare,
    HomeAndFurniture,
    Wholesale,
    Retail,
    Other
}