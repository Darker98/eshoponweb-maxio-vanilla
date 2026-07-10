using Ardalis.GuardClauses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.Web.Pages.Subscriptions;

/// <summary>UC1: browse plans and subscribe (mirrors Pages/Basket/Index).</summary>
[Authorize]
public class PlansModel : PageModel
{
    private readonly ISubscriptionService _subscriptionService;

    public PlansModel(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    public List<PlanViewModel> Plans { get; set; } = new();
    public SubscriptionViewModel? CurrentSubscription { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task OnGet()
    {
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostSubscribeAsync(string productHandle)
    {
        var userReference = RequireUserReference();

        try
        {
            await _subscriptionService.SubscribeAsync(userReference, userReference, productHandle);
        }
        catch (BillingProviderException ex)
        {
            ErrorMessage = ex.Message;
            await LoadAsync();
            return Page();
        }

        return RedirectToPage("./Mine");
    }

    private async Task LoadAsync()
    {
        try
        {
            var plans = await _subscriptionService.ListPlansAsync();
            Plans = plans.Select(p => new PlanViewModel
            {
                Id = p.Id,
                Handle = p.Handle,
                Name = p.Name,
                Price = p.PriceInCents / 100m,
                IntervalUnit = p.IntervalUnit
            }).ToList();
        }
        catch (BillingProviderException ex)
        {
            // UC1 failure scenario: plans cannot be listed (provider unreachable, bad
            // credentials) - show a friendly error; no enrollment is attempted.
            ErrorMessage = "Plans are temporarily unavailable: " + ex.Message;
            return;
        }

        var userReference = RequireUserReference();
        var subscription = await _subscriptionService.GetSubscriptionForUserAsync(userReference);
        CurrentSubscription = subscription is null
            ? null
            : new SubscriptionViewModel
            {
                ProviderSubscriptionId = subscription.ProviderSubscriptionId,
                ProductHandle = subscription.ProductHandle,
                ProductName = subscription.ProductName,
                Price = subscription.PriceInCents / 100m,
                State = subscription.State.ToString(),
                CurrentPeriodEndsAt = subscription.CurrentPeriodEndsAt,
                ScheduledCancellationAt = subscription.ScheduledCancellationAt,
                NextProductHandle = subscription.NextProductHandle,
                IsEnrolled = subscription.IsEnrolled
            };
    }

    private string RequireUserReference()
    {
        Guard.Against.Null(User?.Identity?.Name, nameof(User.Identity.Name));
        return User.Identity.Name!;
    }
}
