using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class PlanChangePreviewDto
{
    public string TargetProductHandle { get; set; } = string.Empty;
    public string Timing { get; set; } = string.Empty;
    public int ProratedAdjustmentInCents { get; set; }
    public int ChargeInCents { get; set; }
    public int PaymentDueInCents { get; set; }
    public int CreditAppliedInCents { get; set; }

    /// <summary>Must be echoed back verbatim on commit - it is what protects against a stale preview (§UC3).</summary>
    public string PreviewToken { get; set; } = string.Empty;

    public static PlanChangePreviewDto FromDomain(PlanChangePreview preview) => new()
    {
        TargetProductHandle = preview.TargetProductHandle,
        Timing = preview.Timing.ToString(),
        ProratedAdjustmentInCents = preview.ProratedAdjustmentInCents,
        ChargeInCents = preview.ChargeInCents,
        PaymentDueInCents = preview.PaymentDueInCents,
        CreditAppliedInCents = preview.CreditAppliedInCents,
        PreviewToken = preview.PreviewToken
    };
}
