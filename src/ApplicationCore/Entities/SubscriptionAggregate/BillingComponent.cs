using Ardalis.GuardClauses;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// A billable component (e.g. the metered "api-call" component) defined on a product family.
/// </summary>
public class BillingComponent
{
    public BillingComponent(long id, string handle, string name, BillingComponentKind kind, decimal unitPrice)
    {
        Guard.Against.NegativeOrZero(id, nameof(id));
        Guard.Against.NullOrEmpty(handle, nameof(handle));

        Id = id;
        Handle = handle;
        Name = name;
        Kind = kind;
        UnitPrice = unitPrice;
    }

    public long Id { get; }
    public string Handle { get; }
    public string Name { get; }
    public BillingComponentKind Kind { get; }
    public decimal UnitPrice { get; }
}
