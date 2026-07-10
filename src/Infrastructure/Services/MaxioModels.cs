using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;

namespace Microsoft.eShopWeb.Infrastructure.Services;

// Internal wire models for the Maxio Advanced Billing REST API. Field names are mapped via
// JsonNamingPolicy.SnakeCaseLower (MaxioJson.Options) against shapes confirmed live against the
// apimatic-hackathon sandbox - see the response examples referenced in code review/PR notes.
// Nothing outside MaxioBillingClient sees these types; they never cross the IBillingClient seam.

internal sealed class MaxioProductDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Handle { get; set; } = string.Empty;
    public int PriceInCents { get; set; }
    public int Interval { get; set; }
    public string IntervalUnit { get; set; } = string.Empty;
    public bool RequireCreditCard { get; set; }
}

internal sealed class MaxioComponentDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Handle { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string? UnitPrice { get; set; }

    /// <summary>Only present when reading a subscription-scoped component (period-to-date usage).</summary>
    public int? UnitBalance { get; set; }
}

internal sealed class MaxioCustomerDto
{
    public long Id { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Reference { get; set; }
}

internal sealed class MaxioSubscriptionDto
{
    public long Id { get; set; }
    public string State { get; set; } = string.Empty;
    public MaxioProductDto? Product { get; set; }
    public MaxioCustomerDto? Customer { get; set; }
    public DateTimeOffset? CurrentPeriodStartedAt { get; set; }
    public DateTimeOffset? CurrentPeriodEndsAt { get; set; }
    public bool CancelAtEndOfPeriod { get; set; }
    public DateTimeOffset? ScheduledCancellationAt { get; set; }
    public DateTimeOffset? DelayedCancelAt { get; set; }
    public string? NextProductHandle { get; set; }
}

internal sealed class MaxioUsageDto
{
    public long Id { get; set; }
    public string? Memo { get; set; }
    public int Quantity { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public long SubscriptionId { get; set; }
    public long ComponentId { get; set; }
    public string ComponentHandle { get; set; } = string.Empty;
}

internal sealed class MaxioMigrationPreviewDto
{
    public int ProratedAdjustmentInCents { get; set; }
    public int ChargeInCents { get; set; }
    public int PaymentDueInCents { get; set; }
    public int CreditAppliedInCents { get; set; }
}

// --- Request envelopes (one per distinct Maxio call shape) ---

internal sealed class MaxioCustomerRequestEnvelope
{
    public MaxioCustomerRequestFields Customer { get; set; } = new();
}

internal sealed class MaxioCustomerRequestFields
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
}

internal sealed class MaxioSubscriptionCreateEnvelope
{
    public MaxioSubscriptionCreateFields Subscription { get; set; } = new();
}

internal sealed class MaxioSubscriptionCreateFields
{
    public string CustomerReference { get; set; } = string.Empty;
    public string ProductHandle { get; set; } = string.Empty;

    /// <summary>
    /// Confirmed against the sandbox: the demo plans have require_credit_card=false, but the
    /// site still refuses to activate a subscription with no payment method unless billing is
    /// collected by invoice/remittance rather than automatic card charge. This is what UC0's
    /// "subscribes without card capture" intent actually requires at the API level.
    /// </summary>
    public string PaymentCollectionMethod { get; set; } = "remittance";
}

internal sealed class MaxioUsageRequestEnvelope
{
    public MaxioUsageRequestFields Usage { get; set; } = new();
}

internal sealed class MaxioUsageRequestFields
{
    public int Quantity { get; set; }
    public string? Memo { get; set; }
}

internal sealed class MaxioMigrationRequestEnvelope
{
    public MaxioMigrationRequestFields Migration { get; set; } = new();
}

internal sealed class MaxioMigrationRequestFields
{
    public string ProductHandle { get; set; } = string.Empty;
    public bool PreservePeriod { get; set; } = true;
}

internal sealed class MaxioDelayedProductChangeEnvelope
{
    public MaxioDelayedProductChangeFields Subscription { get; set; } = new();
}

internal sealed class MaxioDelayedProductChangeFields
{
    public string ProductHandle { get; set; } = string.Empty;
    public bool ProductChangeDelayed { get; set; } = true;
}

internal sealed class MaxioHoldRequestEnvelope
{
    public MaxioHoldRequestFields Hold { get; set; } = new();
}

internal sealed class MaxioHoldRequestFields
{
}

internal sealed class MaxioCancelRequestEnvelope
{
    public MaxioCancelRequestFields Subscription { get; set; } = new();
}

internal sealed class MaxioCancelRequestFields
{
    public string? CancellationMessage { get; set; }
    public string? ReasonCode { get; set; }
}

internal sealed class MaxioDelayedCancelRequestEnvelope
{
    public MaxioDelayedCancelRequestFields Subscription { get; set; } = new();
}

internal sealed class MaxioDelayedCancelRequestFields
{
    public bool CancelAtEndOfPeriod { get; set; } = true;
    public string? CancellationMessage { get; set; }
    public string? ReasonCode { get; set; }
}

/// <summary>
/// JSON (de)serialization for the Maxio API: property names map to snake_case on the wire, and
/// singular resources are unwrapped from their envelope key (e.g. {"subscription": {...}}) -
/// including the array-of-wrapped-objects shape Maxio uses for list endpoints.
/// </summary>
internal static class MaxioJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public static T UnwrapSingle<T>(string json, string wrapperKey)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var target = root.ValueKind == JsonValueKind.Object && root.TryGetProperty(wrapperKey, out var inner)
            ? inner
            : root;

        return target.Deserialize<T>(Options)
            ?? throw new BillingProviderException("Maxio returned an empty or unexpected response body.");
    }

    public static List<T> UnwrapArray<T>(string json, string wrapperKey)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var results = new List<T>();
        if (root.ValueKind != JsonValueKind.Array)
        {
            return results;
        }

        foreach (var element in root.EnumerateArray())
        {
            var target = element.ValueKind == JsonValueKind.Object && element.TryGetProperty(wrapperKey, out var inner)
                ? inner
                : element;

            var item = target.Deserialize<T>(Options);
            if (item is not null)
            {
                results.Add(item);
            }
        }

        return results;
    }

    public static string BuildErrorMessage(HttpStatusCode statusCode, string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
                {
                    var messages = errors.EnumerateArray().Select(e => e.ToString());
                    return $"Maxio API error ({(int)statusCode}): {string.Join("; ", messages)}";
                }

                if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                {
                    return $"Maxio API error ({(int)statusCode}): {message.GetString()}";
                }
            }
        }
        catch (JsonException)
        {
            // Fall through to the raw-body message below.
        }

        return $"Maxio API error ({(int)statusCode}): {body}";
    }
}
