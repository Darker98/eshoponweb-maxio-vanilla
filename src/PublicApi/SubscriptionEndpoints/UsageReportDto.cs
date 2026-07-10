using System;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.PublicApi.SubscriptionEndpoints;

public class UsageReportDto
{
    public long UsageId { get; set; }
    public int QuantityRecorded { get; set; }
    public string? Memo { get; set; }
    public DateTimeOffset RecordedAt { get; set; }

    /// <summary>Null when the period-to-date read-back failed - the usage above still stands (§UC2).</summary>
    public int? PeriodToDateUnitBalance { get; set; }

    public static UsageReportDto FromDomain(UsageReport report) => new()
    {
        UsageId = report.Usage.Id,
        QuantityRecorded = report.Usage.Quantity,
        Memo = report.Usage.Memo,
        RecordedAt = report.Usage.CreatedAt,
        PeriodToDateUnitBalance = report.PeriodToDateUsage?.UnitBalance
    };
}
