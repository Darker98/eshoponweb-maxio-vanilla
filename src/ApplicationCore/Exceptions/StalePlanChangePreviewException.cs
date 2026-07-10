using System;

namespace Microsoft.eShopWeb.ApplicationCore.Exceptions;

/// <summary>
/// Raised by UC3's CommitPlanChangeAsync when the supplied preview token no longer matches a
/// freshly-derived preview (price or proration basis changed between preview and confirm).
/// </summary>
public class StalePlanChangePreviewException : Exception
{
    public StalePlanChangePreviewException(string targetProductHandle)
        : base($"The plan-change preview for '{targetProductHandle}' is stale (pricing or proration changed). Request a new preview before committing.")
    {
        TargetProductHandle = targetProductHandle;
    }

    public string TargetProductHandle { get; }
}
