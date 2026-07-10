using MaxioBillingTestApi.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace MaxioBillingTestApi.Controllers;

/// <summary>
/// Exposes this repo's IBillingClient (implemented by MaxioBillingClient) as HTTP routes, one
/// action per client method, per docs/maxio-billing-service-route-map.md. Every action binds
/// its inputs, calls the client, and returns the client's own typed result untouched - no
/// validation, reshaping, or per-test logic lives here.
///
/// Routes NOT exposed here, and why (legitimate route-map divergences for this repo):
///  - GET .../components/{componentId}.json alone ("component-balance"): this repo has no
///    method that returns just the raw balance - GetComponentUsageAsync always also reads the
///    subscription for period dates, so only the combined "summary" route is exposed.
///  - GET /components/lookup.json?handle= ("metered-component/verify"): no client method calls
///    this Maxio operation (GetMeteredComponentAsync reads by id via the product-family route).
///  - PUT subscriptions/{id} (delayed product change) and POST delayed_cancel (delayed cancel):
///    CommitPlanChangeAsync/CancelAsync each unify their immediate and deferred variants behind
///    one method with a timing argument, so only the immediate-variant route is exposed for
///    each, per the route map's own tie-break rule for that case.
///  - The usages route variant keyed by {subscriptionIdOrReference} with no {componentId}: the
///    variant carrying an explicit {componentId} is exposed instead (same tie-break rule).
/// </summary>
[ApiController]
[Route("api/maxio")]
public class MaxioBillingController : ControllerBase
{
    private readonly IBillingClient _billingClient;

    public MaxioBillingController(IBillingClient billingClient)
    {
        _billingClient = billingClient;
    }

    [HttpGet("product-families/{productFamilyId}/products")]
    public async Task<IActionResult> ListPlans(long productFamilyId, CancellationToken cancellationToken)
    {
        var plans = await _billingClient.ListPlansAsync(cancellationToken);
        return Ok(plans);
    }

    [HttpGet("metered-component")]
    public async Task<IActionResult> GetMeteredComponent(CancellationToken cancellationToken)
    {
        var component = await _billingClient.GetMeteredComponentAsync(cancellationToken);
        return Ok(component);
    }

    [HttpGet("customers/lookup")]
    public async Task<IActionResult> FindCustomer([FromQuery] string reference, CancellationToken cancellationToken)
    {
        var customer = await _billingClient.FindCustomerAsync(reference, cancellationToken);
        return customer is null ? NotFound(new { error = "Customer not found." }) : Ok(customer);
    }

    [HttpPost("customers")]
    public async Task<IActionResult> EnsureCustomer([FromBody] EnsureCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await _billingClient.EnsureCustomerAsync(request.Customer.Reference, request.Customer.Email, request.Customer.FirstName, request.Customer.LastName, cancellationToken);
        return Ok(customer);
    }

    [HttpGet("customers/{customerId}/subscriptions")]
    public async Task<IActionResult> ListSubscriptions(long customerId, CancellationToken cancellationToken)
    {
        var subscriptions = await _billingClient.ListSubscriptionsByCustomerIdAsync(customerId, cancellationToken);
        return Ok(subscriptions);
    }

    [HttpPost("subscriptions")]
    public async Task<IActionResult> CreateSubscription([FromBody] CreateSubscriptionRequest request, CancellationToken cancellationToken)
    {
        var subscription = await _billingClient.CreateSubscriptionAsync(request.Subscription.CustomerReference ?? string.Empty, request.Subscription.ProductHandle, cancellationToken);
        return Ok(subscription);
    }

    [HttpGet("subscriptions/{subscriptionId}")]
    public async Task<IActionResult> GetSubscription(long subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await _billingClient.GetSubscriptionAsync(subscriptionId, cancellationToken);
        return Ok(subscription);
    }

    [HttpPost("subscriptions/{subscriptionId}/components/{componentId}/usages")]
    public async Task<IActionResult> RecordUsage(long subscriptionId, long componentId, [FromBody] RecordUsageRequest request, CancellationToken cancellationToken)
    {
        var usage = await _billingClient.RecordUsageAsync(subscriptionId, request.Usage.Quantity, request.Usage.Memo, cancellationToken);
        return Ok(usage);
    }

    [HttpGet("subscriptions/{subscriptionId}/components/{componentId}/summary")]
    public async Task<IActionResult> GetComponentUsage(long subscriptionId, long componentId, CancellationToken cancellationToken)
    {
        var summary = await _billingClient.GetComponentUsageAsync(subscriptionId, cancellationToken);
        return Ok(summary);
    }

    [HttpPost("subscriptions/{subscriptionId}/migrations/preview")]
    public async Task<IActionResult> PreviewPlanChange(long subscriptionId, [FromBody] PreviewPlanChangeRequest request, CancellationToken cancellationToken)
    {
        var preview = await _billingClient.PreviewProratedPlanChangeAsync(subscriptionId, request.Migration.ProductHandle, cancellationToken);
        return Ok(preview);
    }

    [HttpPost("subscriptions/{subscriptionId}/migrations")]
    public async Task<IActionResult> CommitPlanChange(long subscriptionId, [FromBody] CommitPlanChangeRequest request, CancellationToken cancellationToken)
    {
        var subscription = await _billingClient.CommitPlanChangeAsync(subscriptionId, request.Migration.ProductHandle, PlanChangeTiming.ApplyNowWithProration, cancellationToken);
        return Ok(subscription);
    }

    [HttpPost("subscriptions/{subscriptionId}/hold")]
    public async Task<IActionResult> Pause(long subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await _billingClient.PauseAsync(subscriptionId, cancellationToken);
        return Ok(subscription);
    }

    [HttpPost("subscriptions/{subscriptionId}/resume")]
    public async Task<IActionResult> Resume(long subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await _billingClient.ResumeAsync(subscriptionId, cancellationToken);
        return Ok(subscription);
    }

    [HttpDelete("subscriptions/{subscriptionId}")]
    public async Task<IActionResult> Cancel(long subscriptionId, [FromBody] CancelSubscriptionRequest? request, CancellationToken cancellationToken)
    {
        var reason = request?.Subscription?.CancellationMessage ?? request?.Subscription?.ReasonCode;
        var subscription = await _billingClient.CancelAsync(subscriptionId, CancelTiming.Immediate, reason, cancellationToken);
        return Ok(subscription);
    }

    [HttpPut("subscriptions/{subscriptionId}/reactivate")]
    public async Task<IActionResult> Reactivate(long subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await _billingClient.ReactivateAsync(subscriptionId, cancellationToken);
        return Ok(subscription);
    }
}
