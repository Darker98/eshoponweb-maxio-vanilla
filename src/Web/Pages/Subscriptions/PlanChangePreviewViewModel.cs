using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.Web.Pages.Subscriptions;

public class PlanChangePreviewViewModel
{
    public string TargetProductHandle { get; set; } = string.Empty;
    public PlanChangeTiming Timing { get; set; }
    public decimal ProratedAdjustment { get; set; }
    public decimal Charge { get; set; }
    public decimal PaymentDue { get; set; }
    public decimal CreditApplied { get; set; }
    public string PreviewToken { get; set; } = string.Empty;
}
