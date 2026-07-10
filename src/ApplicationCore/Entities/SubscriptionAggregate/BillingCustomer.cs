using Ardalis.GuardClauses;

namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// The billing provider's customer record, keyed by the stable eShopOnWeb identity reference
/// (see IBillingClient.EnsureCustomerAsync / §4.4 of the integration plan).
/// </summary>
public class BillingCustomer
{
    public BillingCustomer(long id, string reference, string email)
    {
        Guard.Against.NegativeOrZero(id, nameof(id));
        Guard.Against.NullOrEmpty(reference, nameof(reference));

        Id = id;
        Reference = reference;
        Email = email;
    }

    public long Id { get; }
    public string Reference { get; }
    public string Email { get; }
}
