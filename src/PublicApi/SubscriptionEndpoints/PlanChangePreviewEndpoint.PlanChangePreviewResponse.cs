using System;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class PlanChangePreviewEndpointResponse : BaseResponse
{
    public PlanChangePreviewEndpointResponse(Guid correlationId) : base(correlationId)
    {
    }

    public PlanChangePreviewEndpointResponse()
    {
    }

    public PlanChangePreviewDto Preview { get; set; } = new();
}
