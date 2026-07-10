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

/// <summary>
/// UC3, steps 3-4: commits a plan change. The service re-derives a fresh preview and compares
/// it against <see cref="PlanChangeCommitEndpointBody.PreviewToken"/> - a stale token (price or
/// proration basis changed since the customer's last preview) is rejected rather than silently
/// applying a different amount than the one shown.
/// </summary>
public class PlanChangeCommitEndpoint : IEndpoint<IResult, PlanChangeCommitRequest, ISubscriptionService>
{
    public void AddRoute(IEndpointRouteBuilder app)
    {
        app.MapPost("api/subscriptions/plan-change/commit",
            [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] async
            (PlanChangeCommitEndpointBody body, ClaimsPrincipal user, ISubscriptionService subscriptionService) =>
            {
                var request = new PlanChangeCommitRequest
                {
                    UserReference = user.Identity!.Name!,
                    TargetProductHandle = body.TargetProductHandle,
                    Timing = body.Timing,
                    PreviewToken = body.PreviewToken
                };
                return await HandleAsync(request, subscriptionService);
            })
            .Produces<PlanChangeCommitResponse>()
            .WithTags("SubscriptionEndpoints");
    }

    public async Task<IResult> HandleAsync(PlanChangeCommitRequest request, ISubscriptionService subscriptionService)
    {
        var response = new PlanChangeCommitResponse(request.CorrelationId());

        var subscription = await subscriptionService.CommitPlanChangeAsync(request.UserReference, request.TargetProductHandle, request.Timing, request.PreviewToken);
        response.Subscription = SubscriptionDto.FromDomain(subscription);

        return Results.Ok(response);
    }
}
