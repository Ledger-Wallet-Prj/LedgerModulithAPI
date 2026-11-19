using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public sealed class Merchant : UserProfile
{
    public string CompanyName { get; set; } = string.Empty;

    public string PanNumber { get; set; } = string.Empty;

    public BusinessType BusinessType { get; set; }

    public MerchantStatus Status { get; set; } = MerchantStatus.Active;
}

public enum MerchantStatus
{
    Active,
    Suspended,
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