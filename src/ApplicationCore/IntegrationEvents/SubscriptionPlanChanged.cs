using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.IntegrationEvents;

/// <summary>
/// Published by ISubscriptionService after a successful UC3 plan change commit (§2.5).
/// </summary>
public class SubscriptionPlanChanged : INotification
{
    public SubscriptionPlanChanged(string userReference, long providerSubscriptionId, string oldProductHandle, string newProductHandle, PlanChangeTiming timing)
    {
        UserReference = userReference;
        ProviderSubscriptionId = providerSubscriptionId;
        OldProductHandle = oldProductHandle;
        NewProductHandle = newProductHandle;
        Timing = timing;
    }

    public string UserReference { get; }
    public long ProviderSubscriptionId { get; }
    public string OldProductHandle { get; }
    public string NewProductHandle { get; }
    public PlanChangeTiming Timing { get; }
}

public class SubscriptionPlanChangedAuditLogHandler : INotificationHandler<SubscriptionPlanChanged>
{
    private readonly IAppLogger<SubscriptionPlanChangedAuditLogHandler> _logger;

    public SubscriptionPlanChangedAuditLogHandler(IAppLogger<SubscriptionPlanChangedAuditLogHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(SubscriptionPlanChanged notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Subscription {0} for user {1} moved from plan {2} to plan {3} ({4}).",
            notification.ProviderSubscriptionId, notification.UserReference, notification.OldProductHandle, notification.NewProductHandle, notification.Timing);
        return Task.CompletedTask;
    }
}
