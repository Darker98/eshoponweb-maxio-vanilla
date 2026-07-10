using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public enum LifecycleAction
{
    Pause,
    Resume,
    Cancel,
    Reactivate
}

public class LifecycleRequest : BaseRequest
{
    public string UserReference { get; init; } = string.Empty;
    public LifecycleAction Action { get; init; }
    public CancelTiming CancelTiming { get; init; }
    public string? Reason { get; init; }
}

/// <summary>The wire body for POST api/subscriptions/lifecycle.</summary>
public class LifecycleEndpointBody
{
    public LifecycleAction Action { get; set; }

    /// <summary>Only meaningful when Action is Cancel.</summary>
    public CancelTiming CancelTiming { get; set; }
    public string? Reason { get; set; }

    /// <summary>Admin-only: act on another user's subscription (UC4's "Admin (any)" actor).</summary>
    public string? TargetUserReference { get; set; }
}
