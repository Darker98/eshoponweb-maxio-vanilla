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
/// UC2: records one report of metered usage. Actor is "Customer (own usage) or Admin (any
/// subscription)" - a caller in the Administrators role may set <see cref="RecordUsageEndpointBody.TargetUserReference"/>
/// to act on another user's subscription; anyone else is confined to their own.
/// </summary>
public class RecordUsageEndpoint : IEndpoint<IResult, RecordUsageRequest, ISubscriptionService>
{
    public void AddRoute(IEndpointRouteBuilder app)
    {
        app.MapPost("api/subscriptions/usage",
            [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] async
            (RecordUsageEndpointBody body, ClaimsPrincipal user, ISubscriptionService subscriptionService) =>
            {
                var callerReference = user.Identity!.Name!;
                if (!string.IsNullOrWhiteSpace(body.TargetUserReference) &&
                    !string.Equals(body.TargetUserReference, callerReference, System.StringComparison.OrdinalIgnoreCase) &&
                    !user.IsInRole(BlazorShared.Authorization.Constants.Roles.ADMINISTRATORS))
                {
                    // Explicit scheme required: PublicApi's DefaultForbidScheme resolves to
                    // Identity's cookie scheme (a side effect of AddIdentity() running before
                    // AddAuthentication() in Program.cs), which would otherwise redirect to
                    // /Account/AccessDenied instead of returning a plain 403.
                    return Results.Forbid(authenticationSchemes: new[] { JwtBearerDefaults.AuthenticationScheme });
                }

                var targetReference = string.IsNullOrWhiteSpace(body.TargetUserReference) ? callerReference : body.TargetUserReference;
                var request = new RecordUsageRequest { UserReference = targetReference, Quantity = body.Quantity, Memo = body.Memo };
                return await HandleAsync(request, subscriptionService);
            })
            .Produces<RecordUsageResponse>()
            .WithTags("SubscriptionEndpoints");
    }

    public async Task<IResult> HandleAsync(RecordUsageRequest request, ISubscriptionService subscriptionService)
    {
        var response = new RecordUsageResponse(request.CorrelationId());

        var usage = await subscriptionService.RecordUsageAsync(request.UserReference, request.Quantity, request.Memo);
        response.Usage = UsageReportDto.FromDomain(usage);

        return Results.Ok(response);
    }
}
