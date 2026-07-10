using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.ApplicationCore.Interfaces;

/// <summary>
/// The single, provider-agnostic seam between eShopOnWeb and the billing provider (§2.2, §4.2
/// of the integration plan). Exactly one Infrastructure class (MaxioBillingClient) implements
/// this interface, and nothing else in the application talks to the billing provider directly.
/// Implementations normalize the provider's raw responses (and error payloads) into the types
/// declared here.
/// </summary>
public interface IBillingClient
{
    Task<IReadOnlyList<BillingPlan>> ListPlansAsync(CancellationToken cancellationToken = default);

    Task<BillingPlan?> FindPlanAsync(string productHandle, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the configured metered component from the catalog (family-level), used by
    /// IMeteredComponentValidator to confirm it still resolves to a metered-kind component
    /// before UC2 is allowed to record usage.
    /// </summary>
    Task<BillingComponent> GetMeteredComponentAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up an existing customer by the stable eShopOnWeb user reference. Returns null if
    /// no such customer exists yet - does not create one.
    /// </summary>
    Task<BillingCustomer?> FindCustomerAsync(string customerReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Idempotent on <paramref name="customerReference"/>: returns the existing customer if one
    /// is already on file, otherwise creates it (§4.4).
    /// </summary>
    Task<BillingCustomer> EnsureCustomerAsync(string customerReference, string email, string firstName, string lastName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Subscription>> ListSubscriptionsAsync(string customerReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists a customer's subscriptions by the billing provider's own numeric customer id,
    /// calling GET /customers/{customer_id}/subscriptions.json directly - unlike
    /// <see cref="ListSubscriptionsAsync"/>, this performs no reference-to-id resolution first.
    /// </summary>
    Task<IReadOnlyList<Subscription>> ListSubscriptionsByCustomerIdAsync(long customerId, CancellationToken cancellationToken = default);

    Task<Subscription> CreateSubscriptionAsync(string customerReference, string productHandle, CancellationToken cancellationToken = default);

    Task<Subscription> GetSubscriptionAsync(long subscriptionId, CancellationToken cancellationToken = default);

    Task<UsageRecord> RecordUsageAsync(long subscriptionId, int quantity, string? memo, CancellationToken cancellationToken = default);

    Task<ComponentUsageSummary> GetComponentUsageAsync(long subscriptionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Previews an immediate, prorated plan change. Only meaningful for
    /// <see cref="PlanChangeTiming.ApplyNowWithProration"/> - the at-next-renewal path carries
    /// no proration and is computed by the caller from the target plan's list price.
    /// </summary>
    Task<ProrationAmounts> PreviewProratedPlanChangeAsync(long subscriptionId, string targetProductHandle, CancellationToken cancellationToken = default);

    Task<Subscription> CommitPlanChangeAsync(long subscriptionId, string targetProductHandle, PlanChangeTiming timing, CancellationToken cancellationToken = default);

    Task<Subscription> PauseAsync(long subscriptionId, CancellationToken cancellationToken = default);

    Task<Subscription> ResumeAsync(long subscriptionId, CancellationToken cancellationToken = default);

    Task<Subscription> CancelAsync(long subscriptionId, CancelTiming timing, string? reason, CancellationToken cancellationToken = default);

    Task<Subscription> ReactivateAsync(long subscriptionId, CancellationToken cancellationToken = default);
}
