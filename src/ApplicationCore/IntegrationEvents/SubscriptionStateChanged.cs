using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.IntegrationEvents;

/// <summary>
/// Published by ISubscriptionService after a successful UC4 lifecycle transition (pause,
/// resume, cancel, reactivate) (§2.5).
/// </summary>
public class SubscriptionStateChanged : INotification
{
    public SubscriptionStateChanged(string userReference, long providerSubscriptionId, SubscriptionLifecycleState oldState, SubscriptionLifecycleState newState)
    {
        UserReference = userReference;
        ProviderSubscriptionId = providerSubscriptionId;
        OldState = oldState;
        NewState = newState;
    }

    public string UserReference { get; }
    public long ProviderSubscriptionId { get; }
    public SubscriptionLifecycleState OldState { get; }
    public SubscriptionLifecycleState NewState { get; }
}

public class SubscriptionStateChangedAuditLogHandler : INotificationHandler<SubscriptionStateChanged>
{
    private readonly IAppLogger<SubscriptionStateChangedAuditLogHandler> _logger;

    public SubscriptionStateChangedAuditLogHandler(IAppLogger<SubscriptionStateChangedAuditLogHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(SubscriptionStateChanged notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Subscription {0} for user {1} changed state from {2} to {3}.",
            notification.ProviderSubscriptionId, notification.UserReference, notification.OldState, notification.NewState);
        return Task.CompletedTask;
    }
}
