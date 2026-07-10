using Ardalis.GuardClauses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.Web.Pages.Subscriptions;

/// <summary>UC2/UC3/UC4: view and manage the signed-in customer's subscription (mirrors OrderController.MyOrders).</summary>
[Authorize]
public class MineModel : PageModel
{
    private readonly ISubscriptionService _subscriptionService;

    public MineModel(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    public SubscriptionViewModel? Subscription { get; set; }
    public UsageSummaryViewModel? UsageSummary { get; set; }
    public List<PlanViewModel> AlternatePlans { get; set; } = new();
    public PlanChangePreviewViewModel? Preview { get; set; }
    public string? ErrorMessage { get; set; }
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGet()
    {
        if (!await LoadAsync())
        {
            return RedirectToPage("./Plans");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostRecordUsageAsync(int quantity, string? memo)
    {
        var userReference = RequireUserReference();

        try
        {
            var report = await _subscriptionService.RecordUsageAsync(userReference, quantity, memo);
            StatusMessage = report.PeriodToDateUsage is null
                ? $"Recorded {report.Usage.Quantity} unit(s) of usage. Period-to-date total is temporarily unavailable."
                : $"Recorded {report.Usage.Quantity} unit(s) of usage. Period-to-date total: {report.PeriodToDateUsage.UnitBalance}.";
        }
        catch (BillingProviderException ex)
        {
            ErrorMessage = ex.Message;
        }

        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostPreviewPlanChangeAsync(string targetProductHandle, PlanChangeTiming timing)
    {
        var userReference = RequireUserReference();

        try
        {
            var preview = await _subscriptionService.PreviewPlanChangeAsync(userReference, targetProductHandle, timing);
            Preview = new PlanChangePreviewViewModel
            {
                TargetProductHandle = preview.TargetProductHandle,
                Timing = preview.Timing,
                ProratedAdjustment = preview.ProratedAdjustmentInCents / 100m,
                Charge = preview.ChargeInCents / 100m,
                PaymentDue = preview.PaymentDueInCents / 100m,
                CreditApplied = preview.CreditAppliedInCents / 100m,
                PreviewToken = preview.PreviewToken
            };
        }
        catch (Exception ex) when (ex is BillingProviderException or InvalidSubscriptionTransitionException)
        {
            ErrorMessage = ex.Message;
        }

        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCommitPlanChangeAsync(string targetProductHandle, PlanChangeTiming timing, string previewToken)
    {
        var userReference = RequireUserReference();

        try
        {
            var subscription = await _subscriptionService.CommitPlanChangeAsync(userReference, targetProductHandle, timing, previewToken);
            StatusMessage = $"Plan changed to {subscription.ProductName}.";
        }
        catch (Exception ex) when (ex is BillingProviderException or InvalidSubscriptionTransitionException or StalePlanChangePreviewException)
        {
            ErrorMessage = ex.Message;
        }

        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostPauseAsync()
    {
        await ExecuteLifecycleActionAsync(async userReference =>
        {
            var subscription = await _subscriptionService.PauseAsync(userReference);
            StatusMessage = $"Subscription paused ({subscription.State}).";
        });
        return Page();
    }

    public async Task<IActionResult> OnPostResumeAsync()
    {
        await ExecuteLifecycleActionAsync(async userReference =>
        {
            var subscription = await _subscriptionService.ResumeAsync(userReference);
            StatusMessage = $"Subscription resumed ({subscription.State}).";
        });
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(CancelTiming timing, string? reason)
    {
        await ExecuteLifecycleActionAsync(async userReference =>
        {
            var subscription = await _subscriptionService.CancelAsync(userReference, timing, reason);
            StatusMessage = $"Subscription cancellation requested ({subscription.State}).";
        });
        return Page();
    }

    public async Task<IActionResult> OnPostReactivateAsync()
    {
        await ExecuteLifecycleActionAsync(async userReference =>
        {
            var subscription = await _subscriptionService.ReactivateAsync(userReference);
            StatusMessage = $"Subscription reactivated ({subscription.State}).";
        });
        return Page();
    }

    private async Task ExecuteLifecycleActionAsync(Func<string, Task> action)
    {
        var userReference = RequireUserReference();

        try
        {
            await action(userReference);
        }
        catch (Exception ex) when (ex is BillingProviderException or InvalidSubscriptionTransitionException)
        {
            ErrorMessage = ex.Message;
        }

        await LoadAsync();
    }

    private async Task<bool> LoadAsync()
    {
        var userReference = RequireUserReference();

        var subscription = await _subscriptionService.GetSubscriptionForUserAsync(userReference);
        if (subscription is null)
        {
            return false;
        }

        Subscription = new SubscriptionViewModel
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

        try
        {
            var plans = await _subscriptionService.ListPlansAsync();
            AlternatePlans = plans
                .Where(p => !string.Equals(p.Handle, subscription.ProductHandle, StringComparison.OrdinalIgnoreCase))
                .Select(p => new PlanViewModel { Id = p.Id, Handle = p.Handle, Name = p.Name, Price = p.PriceInCents / 100m, IntervalUnit = p.IntervalUnit })
                .ToList();
        }
        catch (BillingProviderException)
        {
            AlternatePlans = new List<PlanViewModel>();
        }

        try
        {
            var usage = await _subscriptionService.GetUsageSummaryAsync(userReference);
            UsageSummary = new UsageSummaryViewModel { UnitBalance = usage.UnitBalance, CurrentPeriodEndsAt = usage.CurrentPeriodEndsAt };
        }
        catch (BillingProviderException)
        {
            UsageSummary = null;
        }

        return true;
    }

    private string RequireUserReference()
    {
        Guard.Against.Null(User?.Identity?.Name, nameof(User.Identity.Name));
        return User.Identity.Name!;
    }
}
