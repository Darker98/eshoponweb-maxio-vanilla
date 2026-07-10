using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.IntegrationEvents;

/// <summary>
/// Published by OrderService.CreateOrderAsync after an order is persisted. Decided in §8: this
/// is the "automatic" trigger for UC2 - one order placed raises one billable usage unit via
/// <see cref="RecordUsageOnOrderPlacedHandler"/>, entirely in-process and best-effort.
/// </summary>
public class OrderPlaced : INotification
{
    public OrderPlaced(string buyerId)
    {
        BuyerId = buyerId;
    }

    /// <summary>
    /// The order's buyer id. Only orders placed by an authenticated user carry the eShopOnWeb
    /// identity reference here (guest checkouts use an anonymous basket cookie id instead) - the
    /// handler resolves no subscription for a guest id and quietly no-ops.
    /// </summary>
    public string BuyerId { get; }
}

public class RecordUsageOnOrderPlacedHandler : INotificationHandler<OrderPlaced>
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IAppLogger<RecordUsageOnOrderPlacedHandler> _logger;

    public RecordUsageOnOrderPlacedHandler(ISubscriptionService subscriptionService, IAppLogger<RecordUsageOnOrderPlacedHandler> logger)
    {
        _subscriptionService = subscriptionService;
        _logger = logger;
    }

    public async Task Handle(OrderPlaced notification, CancellationToken cancellationToken)
    {
        try
        {
            await _subscriptionService.RecordUsageAsync(notification.BuyerId, quantity: 1, memo: "eShopOnWeb order placed", cancellationToken);
        }
        catch (Exception ex)
        {
            // No subscription for this buyer (guest checkout, or no active plan) is the common,
            // expected case here - this hook is a best-effort demo of automatic usage, not a
            // required part of the order lifecycle, so any failure is logged and swallowed.
            _logger.LogWarning("Skipped automatic usage recording for buyer {0}: {1}", notification.BuyerId, ex.Message);
        }
    }
}
