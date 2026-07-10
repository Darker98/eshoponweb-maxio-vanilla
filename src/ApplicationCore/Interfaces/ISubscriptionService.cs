using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.ApplicationCore.Interfaces;

/// <summary>
/// The subscription module's use-case surface (mirrors IOrderService): orchestrates the billing
/// client, applies the transition-legality/idempotency rules from UC1-UC4, and publishes the
/// corresponding best-effort MediatR notification on every state-changing call. Every method is
/// keyed by <c>userReference</c> - the eShopOnWeb identity reference decided in §4.4
/// (<c>User.Identity.Name</c>). Callers acting on behalf of another user (admin flows) simply
/// pass that user's reference instead of their own; there is no separate admin-only surface.
/// </summary>
public interface ISubscriptionService
{
    Task<IReadOnlyList<BillingPlan>> ListPlansAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// UC1: enroll (or return the existing enrollment, idempotently) in a plan. eShopOnWeb's
    /// Identity model (ApplicationUser) carries no first/last name - only the reference
    /// (username/email) - so the billing-provider customer's name is derived from
    /// <paramref name="email"/> rather than requiring a new UI field the plan never asked for.
    /// </summary>
    Task<Subscription> SubscribeAsync(string userReference, string email, string productHandle, CancellationToken cancellationToken = default);

    /// <summary>Returns null if the user has no billing-provider customer record yet.</summary>
    Task<Subscription?> GetSubscriptionForUserAsync(string userReference, CancellationToken cancellationToken = default);

    /// <summary>UC2: record one unit of metered usage and read back the period-to-date total.</summary>
    Task<UsageReport> RecordUsageAsync(string userReference, int quantity, string? memo, CancellationToken cancellationToken = default);

    Task<ComponentUsageSummary> GetUsageSummaryAsync(string userReference, CancellationToken cancellationToken = default);

    /// <summary>UC3, step 2: compute a staleness-protected preview of a plan change.</summary>
    Task<PlanChangePreview> PreviewPlanChangeAsync(string userReference, string targetProductHandle, PlanChangeTiming timing, CancellationToken cancellationToken = default);

    /// <summary>
    /// UC3, steps 3-4: commits a plan change. <paramref name="previewToken"/> must match the
    /// token from the preview the customer confirmed; a fresh preview is re-derived internally
    /// and compared, so a stale confirmation (price/proration basis changed since preview) is
    /// rejected rather than silently applying a different amount than the one shown.
    /// </summary>
    Task<Subscription> CommitPlanChangeAsync(string userReference, string targetProductHandle, PlanChangeTiming timing, string previewToken, CancellationToken cancellationToken = default);

    Task<Subscription> PauseAsync(string userReference, CancellationToken cancellationToken = default);

    Task<Subscription> ResumeAsync(string userReference, CancellationToken cancellationToken = default);

    Task<Subscription> CancelAsync(string userReference, CancelTiming timing, string? reason, CancellationToken cancellationToken = default);

    Task<Subscription> ReactivateAsync(string userReference, CancellationToken cancellationToken = default);
}
