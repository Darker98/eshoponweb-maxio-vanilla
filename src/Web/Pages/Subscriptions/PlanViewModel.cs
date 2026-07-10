namespace Microsoft.eShopWeb.Web.Pages.Subscriptions;

public class PlanViewModel
{
    public long Id { get; set; }
    public string Handle { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string IntervalUnit { get; set; } = string.Empty;
}
