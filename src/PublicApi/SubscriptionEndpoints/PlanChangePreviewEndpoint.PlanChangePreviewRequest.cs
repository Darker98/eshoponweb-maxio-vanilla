using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class PlanChangePreviewRequest : BaseRequest
{
    public string UserReference { get; init; } = string.Empty;
    public string TargetProductHandle { get; init; } = string.Empty;
    public PlanChangeTiming Timing { get; init; }
}

/// <summary>The wire body for POST api/subscriptions/plan-change/preview.</summary>
public class PlanChangePreviewEndpointBody
{
    public string TargetProductHandle { get; set; } = string.Empty;
    public PlanChangeTiming Timing { get; set; }
}
