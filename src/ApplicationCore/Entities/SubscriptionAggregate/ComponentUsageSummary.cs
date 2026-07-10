using System;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// The period-to-date usage balance for a subscription's metered component (UC2).
/// </summary>
public class ComponentUsageSummary
{
    public ComponentUsageSummary(long subscriptionId, string componentHandle, int unitBalance, DateTimeOffset? currentPeriodStartedAt, DateTimeOffset? currentPeriodEndsAt)
    {
        SubscriptionId = subscriptionId;
        ComponentHandle = componentHandle;
        UnitBalance = unitBalance;
        CurrentPeriodStartedAt = currentPeriodStartedAt;
        CurrentPeriodEndsAt = currentPeriodEndsAt;
    }

    public long SubscriptionId { get; }
    public string ComponentHandle { get; }

    /// <summary>
    /// Accumulated usage quantity for the current billing period, read back from the provider.
    /// </summary>
    public int UnitBalance { get; }
    public DateTimeOffset? CurrentPeriodStartedAt { get; }
    public DateTimeOffset? CurrentPeriodEndsAt { get; }
}
