namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// A customer-facing preview of a plan change (UC3 main success scenario, step 2), carrying a
/// deterministic <see cref="PreviewToken"/> that CommitPlanChangeAsync re-derives and compares
/// against at commit time so a stale preview (price or proration basis changed in between) is
/// rejected rather than silently applying a different amount than the one shown.
/// </summary>
public class PlanChangePreview
{
    public PlanChangePreview(
        long subscriptionId,
        string targetProductHandle,
        PlanChangeTiming timing,
        int proratedAdjustmentInCents,
        int chargeInCents,
        int paymentDueInCents,
        int creditAppliedInCents,
        string previewToken)
    {
        SubscriptionId = subscriptionId;
        TargetProductHandle = targetProductHandle;
        Timing = timing;
        ProratedAdjustmentInCents = proratedAdjustmentInCents;
        ChargeInCents = chargeInCents;
        PaymentDueInCents = paymentDueInCents;
        CreditAppliedInCents = creditAppliedInCents;
        PreviewToken = previewToken;
    }

    public long SubscriptionId { get; }
    public string TargetProductHandle { get; }
    public PlanChangeTiming Timing { get; }
    public int ProratedAdjustmentInCents { get; }
    public int ChargeInCents { get; }
    public int PaymentDueInCents { get; }
    public int CreditAppliedInCents { get; }
    public string PreviewToken { get; }
}
