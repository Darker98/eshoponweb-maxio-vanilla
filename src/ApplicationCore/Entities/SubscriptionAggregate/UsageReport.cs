namespace Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

/// <summary>
/// The outcome of recording usage (UC2 main success scenario, steps 2-3): the usage event that
/// was recorded, plus the freshly read-back period-to-date total. Per UC2's failure scenarios,
/// a failed read-back does not fail the whole operation — <see cref="PeriodToDateUsage"/> is
/// null when the read-back could not be completed, and the usage itself still stands.
/// </summary>
public class UsageReport
{
    public UsageReport(UsageRecord usage, ComponentUsageSummary? periodToDateUsage)
    {
        Usage = usage;
        PeriodToDateUsage = periodToDateUsage;
    }

    public UsageRecord Usage { get; }
    public ComponentUsageSummary? PeriodToDateUsage { get; }
}
