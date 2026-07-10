namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class RecordUsageRequest : BaseRequest
{
    public string UserReference { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public string? Memo { get; init; }
}

/// <summary>The wire body for POST api/subscriptions/usage.</summary>
public class RecordUsageEndpointBody
{
    public int Quantity { get; set; }
    public string? Memo { get; set; }

    /// <summary>Admin-only: record usage against another user's subscription (UC2's "Admin (any subscription)" actor).</summary>
    public string? TargetUserReference { get; set; }
}
