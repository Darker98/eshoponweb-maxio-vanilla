using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.IntegrationEvents;

/// <summary>
/// Published by ISubscriptionService after a successful UC1 enrollment (§2.5). Best-effort,
/// in-process, published after the provider call has already succeeded - a handler failure
/// never rolls back the enrollment.
/// </summary>
public class SubscriptionActivated : INotification
{
    public SubscriptionActivated(string userReference, long providerSubscriptionId, string productHandle)
    {
        UserReference = userReference;
        ProviderSubscriptionId = providerSubscriptionId;
        ProductHandle = productHandle;
    }

    public string UserReference { get; }
    public long ProviderSubscriptionId { get; }
    public string ProductHandle { get; }
}

public class SubscriptionActivatedAuditLogHandler : INotificationHandler<SubscriptionActivated>
{
    private readonly IAppLogger<SubscriptionActivatedAuditLogHandler> _logger;

    public SubscriptionActivatedAuditLogHandler(IAppLogger<SubscriptionActivatedAuditLogHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(SubscriptionActivated notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Subscription {0} activated for user {1} on plan {2}.",
            notification.ProviderSubscriptionId, notification.UserReference, notification.ProductHandle);
        return Task.CompletedTask;
    }
}
