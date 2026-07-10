using System;
using Ardalis.GuardClauses;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// A normalized, read-only view of a subscription as it currently exists in the billing
/// provider. Per the integration plan's decision to run stateless (idempotent on the
/// eShopOnWeb user reference, §8), this is not a persisted aggregate: the billing provider is
/// the system of record, and this type is rebuilt from its responses on every request.
/// </summary>
public class Subscription
{
    public Subscription(
        long providerSubscriptionId,
        long providerCustomerId,
        string customerReference,
        string productHandle,
        string productName,
        int priceInCents,
        SubscriptionLifecycleState state,
        DateTimeOffset? currentPeriodStartedAt,
        DateTimeOffset? currentPeriodEndsAt,
        DateTimeOffset? scheduledCancellationAt,
        string? nextProductHandle)
    {
        Guard.Against.NegativeOrZero(providerSubscriptionId, nameof(providerSubscriptionId));

        ProviderSubscriptionId = providerSubscriptionId;
        ProviderCustomerId = providerCustomerId;
        CustomerReference = customerReference;
        ProductHandle = productHandle;
        ProductName = productName;
        PriceInCents = priceInCents;
        State = state;
        CurrentPeriodStartedAt = currentPeriodStartedAt;
        CurrentPeriodEndsAt = currentPeriodEndsAt;
        ScheduledCancellationAt = scheduledCancellationAt;
        NextProductHandle = nextProductHandle;
    }

    public long ProviderSubscriptionId { get; }
    public long ProviderCustomerId { get; }
    public string CustomerReference { get; }
    public string ProductHandle { get; }
    public string ProductName { get; }
    public int PriceInCents { get; }
    public SubscriptionLifecycleState State { get; }
    public DateTimeOffset? CurrentPeriodStartedAt { get; }
    public DateTimeOffset? CurrentPeriodEndsAt { get; }
    public DateTimeOffset? ScheduledCancellationAt { get; }

    /// <summary>
    /// Set when a delayed (at-next-renewal) plan change is pending.
    /// </summary>
    public string? NextProductHandle { get; }

    /// <summary>
    /// True for any state that counts as "already enrolled" for the purposes of UC1's
    /// duplicate-subscribe protection (§UC1 failure scenarios).
    /// </summary>
    public bool IsEnrolled => State is SubscriptionLifecycleState.Active
        or SubscriptionLifecycleState.Trialing
        or SubscriptionLifecycleState.PastDue
        or SubscriptionLifecycleState.OnHold
        or SubscriptionLifecycleState.PendingCancellation
        or SubscriptionLifecycleState.Unpaid
        or SubscriptionLifecycleState.AwaitingSignup;
}
