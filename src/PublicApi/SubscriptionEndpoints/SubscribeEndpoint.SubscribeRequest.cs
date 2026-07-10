namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class SubscribeRequest : BaseRequest
{
    public string UserReference { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string ProductHandle { get; init; } = string.Empty;
}
