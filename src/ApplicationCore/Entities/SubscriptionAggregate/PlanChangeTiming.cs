namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// The two plan-change timing options offered by UC3: an immediate, prorated change, or a
/// change deferred to the next renewal with no proration.
/// </summary>
public enum PlanChangeTiming
{
    ApplyNowWithProration,
    AtNextRenewalWithoutProration
}
