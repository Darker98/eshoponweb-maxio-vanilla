namespace Microsoft.eShopWeb.Web.Pages.Subscriptions;

public class SubscriptionViewModel
{
    public long ProviderSubscriptionId { get; set; }
    public string ProductHandle { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string State { get; set; } = string.Empty;
    public DateTimeOffset? CurrentPeriodEndsAt { get; set; }
    public DateTimeOffset? ScheduledCancellationAt { get; set; }
    public string? NextProductHandle { get; set; }
    public bool IsEnrolled { get; set; }
}
