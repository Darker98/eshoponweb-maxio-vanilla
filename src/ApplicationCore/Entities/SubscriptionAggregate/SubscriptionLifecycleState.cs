using System.Text.Json.Serialization;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// Provider-agnostic subscription lifecycle state. IBillingClient implementations normalize
/// the billing provider's raw state representation into this enumeration.
/// </summary>
/// <remarks>
/// Serializes as its member name rather than its ordinal - this is a property of the type
/// itself (state names are categorical data, not numeric), not a per-endpoint or global
/// serializer option.
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SubscriptionLifecycleState
{
    Unknown = 0,
    Active,
    Trialing,
    PastDue,
    OnHold,

    /// <summary>
    /// Active, but a cancellation has been scheduled for the end of the current period.
    /// </summary>
    PendingCancellation,
    Canceled,
    Expired,
    TrialEnded,
    Unpaid,
    AwaitingSignup,
    Other
}
