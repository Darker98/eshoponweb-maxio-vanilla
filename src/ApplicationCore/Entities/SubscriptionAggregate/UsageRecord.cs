using System;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// A single unit-of-usage event recorded against a subscription's metered component.
/// </summary>
public class UsageRecord
{
    public UsageRecord(long id, int quantity, string? memo, DateTimeOffset createdAt)
    {
        Id = id;
        Quantity = quantity;
        Memo = memo;
        CreatedAt = createdAt;
    }

    public long Id { get; }
    public int Quantity { get; }
    public string? Memo { get; }
    public DateTimeOffset CreatedAt { get; }
}
