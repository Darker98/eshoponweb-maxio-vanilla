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

/// <summary>UC3, step 2: previews a plan change before the customer confirms it.</summary>
public class PlanChangePreviewEndpoint : IEndpoint<IResult, PlanChangePreviewRequest, ISubscriptionService>
{
    public void AddRoute(IEndpointRouteBuilder app)
    {
        app.MapPost("api/subscriptions/plan-change/preview",
            [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] async
            (PlanChangePreviewEndpointBody body, ClaimsPrincipal user, ISubscriptionService subscriptionService) =>
            {
                var request = new PlanChangePreviewRequest
                {
                    UserReference = user.Identity!.Name!,
                    TargetProductHandle = body.TargetProductHandle,
                    Timing = body.Timing
                };
                return await HandleAsync(request, subscriptionService);
            })
            .Produces<PlanChangePreviewEndpointResponse>()
            .WithTags("SubscriptionEndpoints");
    }

    public async Task<IResult> HandleAsync(PlanChangePreviewRequest request, ISubscriptionService subscriptionService)
    {
        var response = new PlanChangePreviewEndpointResponse(request.CorrelationId());

        var preview = await subscriptionService.PreviewPlanChangeAsync(request.UserReference, request.TargetProductHandle, request.Timing);
        response.Preview = PlanChangePreviewDto.FromDomain(preview);

        return Results.Ok(response);
    }
}
