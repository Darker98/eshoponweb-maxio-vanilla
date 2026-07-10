using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.Services;

/// <summary>
/// Validates, once per process lifetime, that the configured metered component still resolves
/// to a metered-kind component on the billing provider (UC2 precondition). Registered as a
/// singleton so the result is cached across requests; the composition root triggers the first
/// check at startup (best-effort), and RecordUsageAsync triggers it lazily otherwise - either
/// way only one live catalog read ever happens.
/// </summary>
public class MeteredComponentValidator : IMeteredComponentValidator
{
    private readonly IBillingClient _billingClient;
    private readonly IAppLogger<MeteredComponentValidator> _logger;
    private readonly object _gate = new();
    private Task<bool>? _validation;

    public MeteredComponentValidator(IBillingClient billingClient, IAppLogger<MeteredComponentValidator> logger)
    {
        _billingClient = billingClient;
        _logger = logger;
    }

    public Task<bool> EnsureValidAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _validation ??= ValidateAsync(cancellationToken);
            return _validation;
        }
    }

    private async Task<bool> ValidateAsync(CancellationToken cancellationToken)
    {
        try
        {
            var component = await _billingClient.GetMeteredComponentAsync(cancellationToken);
            if (component.Kind != BillingComponentKind.Metered)
            {
                _logger.LogWarning(
                    "Configured metered component '{0}' is not of metered kind (actual: {1}); UC2 usage recording is disabled until the sandbox seed is fixed.",
                    component.Handle, component.Kind);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to validate the configured metered component: {0}", ex.Message);
            return false;
        }
    }
}
