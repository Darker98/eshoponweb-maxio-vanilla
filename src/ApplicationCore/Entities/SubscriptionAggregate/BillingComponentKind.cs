using System.Text.Json.Serialization;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// Mirrors the billing provider's component "kind" enumeration, normalized away from
/// provider-specific string values by the IBillingClient implementation.
/// </summary>
/// <remarks>
/// Serializes as its member name rather than its ordinal - this is a property of the type
/// itself (kind names are categorical data, not numeric), not a per-endpoint or global
/// serializer option.
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BillingComponentKind
{
    Unknown = 0,
    Metered,
    QuantityBased,
    OnOff,
    PrepaidUsage,
    EventBased
}
