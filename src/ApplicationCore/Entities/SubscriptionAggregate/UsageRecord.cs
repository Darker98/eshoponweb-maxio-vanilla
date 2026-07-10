using System;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// A single unit-of-usage event recorded against a subscription's metered component.
/// </summary>
public class UsageRecord
{
    public UsageRecord(long id, int quantity, string? memo, DateTimeOffset createdAt, long subscriptionId, long componentId, string componentHandle)
    {
        Id = id;
        Quantity = quantity;
        Memo = memo;
        CreatedAt = createdAt;
        SubscriptionId = subscriptionId;
        ComponentId = componentId;
        ComponentHandle = componentHandle;
    }

    public long Id { get; }
    public int Quantity { get; }
    public string? Memo { get; }
    public DateTimeOffset CreatedAt { get; }
    public long SubscriptionId { get; }
    public long ComponentId { get; }
    public string ComponentHandle { get; }
}
