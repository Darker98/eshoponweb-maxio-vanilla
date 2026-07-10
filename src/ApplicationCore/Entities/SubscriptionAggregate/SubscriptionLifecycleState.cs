namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// Provider-agnostic subscription lifecycle state. IBillingClient implementations normalize
/// the billing provider's raw state representation into this enumeration.
/// </summary>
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
