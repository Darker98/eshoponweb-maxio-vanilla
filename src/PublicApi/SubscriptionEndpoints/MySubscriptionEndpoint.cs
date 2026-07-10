using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using MinimalApi.Endpoint;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

/// <summary>UC1/UC3/UC4: reads the authenticated caller's current subscription, if any.</summary>
public class MySubscriptionEndpoint : IEndpoint<IResult, UserReferenceRequest, ISubscriptionService>
{
    public void AddRoute(IEndpointRouteBuilder app)
    {
        app.MapGet("api/subscriptions/mine",
            [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] async
            (ClaimsPrincipal user, ISubscriptionService subscriptionService) =>
            {
                return await HandleAsync(new UserReferenceRequest(user.Identity!.Name!), subscriptionService);
            })
            .Produces<MySubscriptionResponse>()
            .WithTags("SubscriptionEndpoints");
    }

    public async Task<IResult> HandleAsync(UserReferenceRequest request, ISubscriptionService subscriptionService)
    {
        var response = new MySubscriptionResponse(request.CorrelationId());

        var subscription = await subscriptionService.GetSubscriptionForUserAsync(request.UserReference);
        response.Subscription = subscription is null ? null : SubscriptionDto.FromDomain(subscription);

        return Results.Ok(response);
    }
}
