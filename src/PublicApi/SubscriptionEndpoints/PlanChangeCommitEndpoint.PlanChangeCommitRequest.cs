using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class PlanChangeCommitRequest : BaseRequest
{
    public string UserReference { get; init; } = string.Empty;
    public string TargetProductHandle { get; init; } = string.Empty;
    public PlanChangeTiming Timing { get; init; }
    public string PreviewToken { get; init; } = string.Empty;
}

/// <summary>The wire body for POST api/subscriptions/plan-change/commit.</summary>
public class PlanChangeCommitEndpointBody
{
    public string TargetProductHandle { get; set; } = string.Empty;
    public PlanChangeTiming Timing { get; set; }

    /// <summary>Must be the PreviewToken from a prior call to the preview endpoint (§UC3).</summary>
    public string PreviewToken { get; set; } = string.Empty;
}
