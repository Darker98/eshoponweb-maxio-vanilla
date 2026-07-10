using System;
using Ardalis.GuardClauses;

namespace Microsoft.eShopWeb.Infrastructure.Configuration;

/// <summary>
/// Typed configuration for the Maxio Advanced Billing integration (§2.3, §5 of the integration
/// plan). Bound from the "Maxio" configuration section - credentials come from user-secrets,
/// everything else may additionally be overridden per environment/host.
/// </summary>
public class MaxioSettings
{
    /// <summary>Never logged, never committed - sourced from user-secrets / environment variables only.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public string Subdomain { get; set; } = string.Empty;

    /// <summary>Maxio data-center region (US/EU) - a separate axis from the deployment target below.</summary>
    public string Environment { get; set; } = "US";

    /// <summary>
    /// Explicit outbound target-server override. When set, the client targets it verbatim,
    /// regardless of <see cref="Subdomain"/> - this is what lets the identical build point at
    /// production, a dev/sandbox tenant, or a local mock server purely through configuration.
    /// </summary>
    public string? BaseUrl { get; set; }

    public string ProductFamilyHandle { get; set; } = string.Empty;
    public long ProductFamilyId { get; set; }

    public string DefaultProductHandle { get; set; } = string.Empty;
    public long DefaultProductId { get; set; }

    public string AlternateProductHandle { get; set; } = string.Empty;
    public long AlternateProductId { get; set; }

    public string MeteredComponentHandle { get; set; } = string.Empty;
    public long MeteredComponentId { get; set; }

    /// <summary>
    /// Resolution order mandated by §2.3: an explicit <see cref="BaseUrl"/> always wins,
    /// verbatim; only when it is absent is the host derived from <see cref="Subdomain"/> (+
    /// region). Implementers must not silently ignore an explicit BaseUrl in favor of the
    /// subdomain-derived host.
    /// </summary>
    public Uri ResolveBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(BaseUrl))
        {
            return new Uri(BaseUrl, UriKind.Absolute);
        }

        Guard.Against.NullOrWhiteSpace(Subdomain, nameof(Subdomain), "Maxio:Subdomain must be configured when Maxio:BaseUrl is not set.");

        var host = string.Equals(Environment, "EU", StringComparison.OrdinalIgnoreCase)
            ? $"https://{Subdomain}.ebilling.maxio.com"
            : $"https://{Subdomain}.chargify.com";

        return new Uri(host, UriKind.Absolute);
    }
}
