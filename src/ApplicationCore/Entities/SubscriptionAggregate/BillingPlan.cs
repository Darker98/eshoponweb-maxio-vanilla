using Ardalis.GuardClauses;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// A recurring plan (billing provider "product") that a customer can subscribe to.
/// </summary>
public class BillingPlan
{
    public BillingPlan(long id, string handle, string name, int priceInCents, int interval, string intervalUnit, bool requiresCreditCard)
    {
        Guard.Against.NegativeOrZero(id, nameof(id));
        Guard.Against.NullOrEmpty(handle, nameof(handle));
        Guard.Against.NullOrEmpty(name, nameof(name));

        Id = id;
        Handle = handle;
        Name = name;
        PriceInCents = priceInCents;
        Interval = interval;
        IntervalUnit = intervalUnit;
        RequiresCreditCard = requiresCreditCard;
    }

    public long Id { get; }
    public string Handle { get; }
    public string Name { get; }
    public int PriceInCents { get; }
    public int Interval { get; }
    public string IntervalUnit { get; }
    public bool RequiresCreditCard { get; }
}
