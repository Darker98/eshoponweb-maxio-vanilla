namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// The raw proration figures returned by the billing provider when previewing an immediate,
/// prorated plan change (UC3). Provider-mechanical only; see <see cref="PlanChangePreview"/>
/// for the customer-facing, staleness-protected preview built from these figures.
/// </summary>
public class ProrationAmounts
{
    public ProrationAmounts(int proratedAdjustmentInCents, int chargeInCents, int paymentDueInCents, int creditAppliedInCents)
    {
        ProratedAdjustmentInCents = proratedAdjustmentInCents;
        ChargeInCents = chargeInCents;
        PaymentDueInCents = paymentDueInCents;
        CreditAppliedInCents = creditAppliedInCents;
    }

    public int ProratedAdjustmentInCents { get; }
    public int ChargeInCents { get; }
    public int PaymentDueInCents { get; }
    public int CreditAppliedInCents { get; }
}
