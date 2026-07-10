namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

/// <summary>A BaseRequest carrying just the eShopOnWeb identity reference (§4.4) to act on.</summary>
public class UserReferenceRequest : BaseRequest
{
    public string UserReference { get; }

    public UserReferenceRequest(string userReference)
    {
        UserReference = userReference;
    }
}
