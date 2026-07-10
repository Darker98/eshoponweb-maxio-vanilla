namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// Mirrors the billing provider's component "kind" enumeration, normalized away from
/// provider-specific string values by the IBillingClient implementation.
/// </summary>
public enum BillingComponentKind
{
    Unknown = 0,
    Metered,
    QuantityBased,
    OnOff,
    PrepaidUsage,
    EventBased
}
