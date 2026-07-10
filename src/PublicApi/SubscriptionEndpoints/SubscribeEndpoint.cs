using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using MinimalApi.Endpoint;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

/// <summary>
/// UC1: enrolls the authenticated (JWT) caller in a plan (mirrors CreateCatalogItemEndpoint).
/// The eShopOnWeb identity reference (§4.4) is always taken from the caller's own token, never
/// from the request body, so a caller can only ever subscribe themselves.
/// </summary>
public class SubscribeEndpoint : IEndpoint<IResult, SubscribeRequest, ISubscriptionService>
{
    public void AddRoute(IEndpointRouteBuilder app)
    {
        app.MapPost("api/subscriptions/subscribe",
            [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] async
            (SubscribeEndpointBody body, System.Security.Claims.ClaimsPrincipal user, ISubscriptionService subscriptionService) =>
            {
                var userReference = user.Identity!.Name!;
                var request = new SubscribeRequest
                {
                    UserReference = userReference,
                    Email = userReference,
                    ProductHandle = body.ProductHandle
                };
                return await HandleAsync(request, subscriptionService);
            })
            .Produces<SubscribeResponse>()
            .WithTags("SubscriptionEndpoints");
    }

    public async Task<IResult> HandleAsync(SubscribeRequest request, ISubscriptionService subscriptionService)
    {
        var response = new SubscribeResponse(request.CorrelationId());

        var subscription = await subscriptionService.SubscribeAsync(request.UserReference, request.Email, request.ProductHandle);
        response.Subscription = SubscriptionDto.FromDomain(subscription);

        return Results.Ok(response);
    }
}

/// <summary>The wire body for POST api/subscriptions/subscribe - the user reference/email are supplied by the caller's token, not the body.</summary>
public class SubscribeEndpointBody
{
    public string ProductHandle { get; set; } = string.Empty;
}
