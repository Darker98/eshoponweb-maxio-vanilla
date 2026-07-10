using System;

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
}
