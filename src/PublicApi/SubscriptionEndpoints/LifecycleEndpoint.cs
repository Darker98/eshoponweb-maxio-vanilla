using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using MinimalApi.Endpoint;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

/// <summary>
/// UC4: one management surface for pause / resume / cancel (immediate or end-of-period) /
/// reactivate. Actor is "Customer (own subscription) or Admin (any)" - a caller in the
/// Administrators role may set <see cref="LifecycleEndpointBody.TargetUserReference"/> to act on
/// another user's subscription; anyone else is confined to their own.
/// </summary>
public class LifecycleEndpoint : IEndpoint<IResult, LifecycleRequest, ISubscriptionService>
{
    public void AddRoute(IEndpointRouteBuilder app)
    {
        app.MapPost("api/subscriptions/lifecycle",
            [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] async
            (LifecycleEndpointBody body, ClaimsPrincipal user, ISubscriptionService subscriptionService) =>
            {
                var callerReference = user.Identity!.Name!;
                if (!string.IsNullOrWhiteSpace(body.TargetUserReference) &&
                    !string.Equals(body.TargetUserReference, callerReference, System.StringComparison.OrdinalIgnoreCase) &&
                    !user.IsInRole(BlazorShared.Authorization.Constants.Roles.ADMINISTRATORS))
                {
                    // See RecordUsageEndpoint for why the scheme must be explicit here.
                    return Results.Forbid(authenticationSchemes: new[] { JwtBearerDefaults.AuthenticationScheme });
                }

                var targetReference = string.IsNullOrWhiteSpace(body.TargetUserReference) ? callerReference : body.TargetUserReference;
                var request = new LifecycleRequest
                {
                    UserReference = targetReference,
                    Action = body.Action,
                    CancelTiming = body.CancelTiming,
                    Reason = body.Reason
                };
                return await HandleAsync(request, subscriptionService);
            })
            .Produces<LifecycleResponse>()
            .WithTags("SubscriptionEndpoints");
    }

    public async Task<IResult> HandleAsync(LifecycleRequest request, ISubscriptionService subscriptionService)
    {
        var response = new LifecycleResponse(request.CorrelationId());

        var subscription = request.Action switch
        {
            LifecycleAction.Pause => await subscriptionService.PauseAsync(request.UserReference),
            LifecycleAction.Resume => await subscriptionService.ResumeAsync(request.UserReference),
            LifecycleAction.Cancel => await subscriptionService.CancelAsync(request.UserReference, request.CancelTiming, request.Reason),
            LifecycleAction.Reactivate => await subscriptionService.ReactivateAsync(request.UserReference),
            _ => throw new System.ArgumentOutOfRangeException(nameof(request.Action), request.Action, "Unknown lifecycle action.")
        };

        response.Subscription = SubscriptionDto.FromDomain(subscription);
        return Results.Ok(response);
    }
}
