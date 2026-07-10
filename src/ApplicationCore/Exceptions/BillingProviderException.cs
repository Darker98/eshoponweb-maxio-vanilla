using System;
using System.Net;

namespace Microsoft.eShopWeb.ApplicationCore.Exceptions;

/// <summary>
/// Raised for any billing-provider or subscription-module failure that should be surfaced to
/// the caller: an unresolved plan/component handle, a rejected provider call, or a missing
/// subscription/customer record.
/// </summary>
public class BillingProviderException : Exception
{
    public BillingProviderException(string message) : base(message)
    {
    }

    public BillingProviderException(string message, Exception innerException) : base(message, innerException)
    {
    }

    /// <summary>
    /// Raised when the billing provider itself responded with a non-success status. Captures
    /// that status code so callers can distinguish a provider-side rejection (e.g. 404/422 -
    /// bad input, unknown resource, illegal state) from a provider outage (5xx, unreachable),
    /// rather than collapsing every failure into one generic response.
    /// </summary>
    public BillingProviderException(string message, HttpStatusCode providerStatusCode) : base(message)
    {
        ProviderStatusCode = providerStatusCode;
    }

    /// <summary>
    /// The billing provider's own HTTP status code, when the failure came from a response it
    /// actually sent (as opposed to the provider being unreachable, which carries no status).
    /// </summary>
    public HttpStatusCode? ProviderStatusCode { get; }
}
