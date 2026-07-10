using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace Microsoft.eShopWeb.Infrastructure.Services;

/// <summary>
/// The single, concrete integration point with Maxio Advanced Billing (§2.2, §4.1). Every
/// endpoint and payload shape used here was confirmed live against the apimatic-hackathon
/// sandbox before this class was written (HTTP Basic auth with the API key as username and
/// literal "x" as password; https://{subdomain}.chargify.com / https://{subdomain}.ebilling.maxio.com
/// hosts; envelope-wrapped JSON resources).
/// </summary>
public sealed class MaxioBillingClient : IBillingClient
{
    private readonly HttpClient _httpClient;
    private readonly MaxioSettings _settings;

    public MaxioBillingClient(HttpClient httpClient, IOptions<MaxioSettings> settings)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
    }

    public async Task<IReadOnlyList<BillingPlan>> ListPlansAsync(CancellationToken cancellationToken = default)
    {
        var body = await GetAsync($"product_families/{_settings.ProductFamilyId}/products.json", cancellationToken);
        return MaxioJson.UnwrapArray<MaxioProductDto>(body, "product").Select(MapPlan).ToList();
    }

    public async Task<BillingPlan?> FindPlanAsync(string productHandle, CancellationToken cancellationToken = default)
    {
        var plans = await ListPlansAsync(cancellationToken);
        return plans.FirstOrDefault(p => string.Equals(p.Handle, productHandle, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<BillingComponent> GetMeteredComponentAsync(CancellationToken cancellationToken = default)
    {
        var body = await GetAsync($"product_families/{_settings.ProductFamilyId}/components/{_settings.MeteredComponentId}.json", cancellationToken);
        var dto = MaxioJson.UnwrapSingle<MaxioComponentDto>(body, "component");
        return MapComponent(dto);
    }

    public async Task<BillingCustomer?> FindCustomerAsync(string customerReference, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"customers/lookup.json?reference={Uri.EscapeDataString(customerReference)}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return MapCustomer(MaxioJson.UnwrapSingle<MaxioCustomerDto>(body, "customer"));
    }

    public async Task<BillingCustomer> EnsureCustomerAsync(string customerReference, string email, string firstName, string lastName, CancellationToken cancellationToken = default)
    {
        var existing = await FindCustomerAsync(customerReference, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var payload = new MaxioCustomerRequestEnvelope
        {
            Customer = new MaxioCustomerRequestFields
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Reference = customerReference
            }
        };

        var body = await PostAsync("customers.json", payload, cancellationToken);
        return MapCustomer(MaxioJson.UnwrapSingle<MaxioCustomerDto>(body, "customer"));
    }

    public async Task<IReadOnlyList<Subscription>> ListSubscriptionsAsync(string customerReference, CancellationToken cancellationToken = default)
    {
        var customer = await FindCustomerAsync(customerReference, cancellationToken);
        if (customer is null)
        {
            return Array.Empty<Subscription>();
        }

        var body = await GetAsync($"customers/{customer.Id}/subscriptions.json", cancellationToken);
        return MaxioJson.UnwrapArray<MaxioSubscriptionDto>(body, "subscription").Select(MapSubscription).ToList();
    }

    public async Task<IReadOnlyList<Subscription>> ListSubscriptionsByCustomerIdAsync(long customerId, CancellationToken cancellationToken = default)
    {
        var body = await GetAsync($"customers/{customerId}/subscriptions.json", cancellationToken);
        return MaxioJson.UnwrapArray<MaxioSubscriptionDto>(body, "subscription").Select(MapSubscription).ToList();
    }

    public async Task<Subscription> CreateSubscriptionAsync(string customerReference, string productHandle, CancellationToken cancellationToken = default)
    {
        var payload = new MaxioSubscriptionCreateEnvelope
        {
            Subscription = new MaxioSubscriptionCreateFields
            {
                CustomerReference = customerReference,
                ProductHandle = productHandle
            }
        };

        var body = await PostAsync("subscriptions.json", payload, cancellationToken);
        return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
    }

    public async Task<Subscription> GetSubscriptionAsync(long subscriptionId, CancellationToken cancellationToken = default)
    {
        var body = await GetAsync($"subscriptions/{subscriptionId}.json", cancellationToken);
        return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
    }

    public async Task<UsageRecord> RecordUsageAsync(long subscriptionId, int quantity, string? memo, CancellationToken cancellationToken = default)
    {
        var payload = new MaxioUsageRequestEnvelope { Usage = new MaxioUsageRequestFields { Quantity = quantity, Memo = memo } };
        var body = await PostAsync($"subscriptions/{subscriptionId}/components/{_settings.MeteredComponentId}/usages.json", payload, cancellationToken);
        var dto = MaxioJson.UnwrapSingle<MaxioUsageDto>(body, "usage");
        return new UsageRecord(dto.Id, dto.Quantity, dto.Memo, dto.CreatedAt, dto.SubscriptionId, dto.ComponentId, dto.ComponentHandle);
    }

    public async Task<ComponentUsageSummary> GetComponentUsageAsync(long subscriptionId, CancellationToken cancellationToken = default)
    {
        var body = await GetAsync($"subscriptions/{subscriptionId}/components/{_settings.MeteredComponentId}.json", cancellationToken);
        var dto = MaxioJson.UnwrapSingle<MaxioComponentDto>(body, "component");

        var subscription = await GetSubscriptionAsync(subscriptionId, cancellationToken);

        return new ComponentUsageSummary(subscriptionId, dto.Handle, dto.UnitBalance ?? 0, subscription.CurrentPeriodStartedAt, subscription.CurrentPeriodEndsAt);
    }

    public async Task<ProrationAmounts> PreviewProratedPlanChangeAsync(long subscriptionId, string targetProductHandle, CancellationToken cancellationToken = default)
    {
        var payload = new MaxioMigrationRequestEnvelope { Migration = new MaxioMigrationRequestFields { ProductHandle = targetProductHandle, PreservePeriod = true } };
        var body = await PostAsync($"subscriptions/{subscriptionId}/migrations/preview.json", payload, cancellationToken);
        var dto = MaxioJson.UnwrapSingle<MaxioMigrationPreviewDto>(body, "migration");
        return new ProrationAmounts(dto.ProratedAdjustmentInCents, dto.ChargeInCents, dto.PaymentDueInCents, dto.CreditAppliedInCents);
    }

    public async Task<Subscription> CommitPlanChangeAsync(long subscriptionId, string targetProductHandle, PlanChangeTiming timing, CancellationToken cancellationToken = default)
    {
        string body;
        if (timing == PlanChangeTiming.ApplyNowWithProration)
        {
            var payload = new MaxioMigrationRequestEnvelope { Migration = new MaxioMigrationRequestFields { ProductHandle = targetProductHandle, PreservePeriod = true } };
            body = await PostAsync($"subscriptions/{subscriptionId}/migrations.json", payload, cancellationToken);
        }
        else
        {
            var payload = new MaxioDelayedProductChangeEnvelope { Subscription = new MaxioDelayedProductChangeFields { ProductHandle = targetProductHandle, ProductChangeDelayed = true } };
            body = await PutAsync($"subscriptions/{subscriptionId}.json", payload, cancellationToken);
        }

        return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
    }

    public async Task<Subscription> PauseAsync(long subscriptionId, CancellationToken cancellationToken = default)
    {
        var body = await PostAsync($"subscriptions/{subscriptionId}/hold.json", new MaxioHoldRequestEnvelope(), cancellationToken);
        return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
    }

    public async Task<Subscription> ResumeAsync(long subscriptionId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsync($"subscriptions/{subscriptionId}/resume.json", content: null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
    }

    public async Task<Subscription> CancelAsync(long subscriptionId, CancelTiming timing, string? reason, CancellationToken cancellationToken = default)
    {
        if (timing == CancelTiming.Immediate)
        {
            var payload = new MaxioCancelRequestEnvelope { Subscription = new MaxioCancelRequestFields { CancellationMessage = reason, ReasonCode = reason } };
            var body = await DeleteAsync($"subscriptions/{subscriptionId}.json", payload, cancellationToken);
            return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
        }

        var delayedPayload = new MaxioDelayedCancelRequestEnvelope
        {
            Subscription = new MaxioDelayedCancelRequestFields { CancelAtEndOfPeriod = true, CancellationMessage = reason, ReasonCode = reason }
        };
        await PostAsync($"subscriptions/{subscriptionId}/delayed_cancel.json", delayedPayload, cancellationToken);

        // delayed_cancel.json responds with a bare {"message": "..."} body, not the
        // subscription itself (confirmed live) - re-read the subscription for its authoritative,
        // post-transition state.
        return await GetSubscriptionAsync(subscriptionId, cancellationToken);
    }

    public async Task<Subscription> ReactivateAsync(long subscriptionId, CancellationToken cancellationToken = default)
    {
        var body = await PutAsync($"subscriptions/{subscriptionId}/reactivate.json", new { }, cancellationToken);
        return MapSubscription(MaxioJson.UnwrapSingle<MaxioSubscriptionDto>(body, "subscription"));
    }

    // --- mapping ---

    private static BillingPlan MapPlan(MaxioProductDto dto) =>
        new(dto.Id, dto.Handle, dto.Name, dto.PriceInCents, dto.Interval, dto.IntervalUnit, dto.RequireCreditCard);

    private static BillingCustomer MapCustomer(MaxioCustomerDto dto) =>
        new(dto.Id, dto.Reference ?? string.Empty, dto.Email);

    private static BillingComponent MapComponent(MaxioComponentDto dto)
    {
        var unitPrice = decimal.TryParse(dto.UnitPrice, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;
        return new BillingComponent(dto.Id, dto.Handle, dto.Name, MapComponentKind(dto.Kind), unitPrice);
    }

    private static BillingComponentKind MapComponentKind(string kind) => kind switch
    {
        "metered_component" => BillingComponentKind.Metered,
        "quantity_based_component" => BillingComponentKind.QuantityBased,
        "on_off_component" => BillingComponentKind.OnOff,
        "prepaid_usage_component" => BillingComponentKind.PrepaidUsage,
        "event_based_component" => BillingComponentKind.EventBased,
        _ => BillingComponentKind.Unknown
    };

    private static Subscription MapSubscription(MaxioSubscriptionDto dto)
    {
        var state = MapState(dto.State, dto.CancelAtEndOfPeriod);
        return new Subscription(
            dto.Id,
            dto.Customer?.Id ?? 0,
            dto.Customer?.Reference ?? string.Empty,
            dto.Product?.Handle ?? string.Empty,
            dto.Product?.Name ?? string.Empty,
            dto.Product?.PriceInCents ?? 0,
            state,
            dto.CurrentPeriodStartedAt,
            dto.CurrentPeriodEndsAt,
            dto.ScheduledCancellationAt ?? dto.DelayedCancelAt,
            dto.NextProductHandle);
    }

    private static SubscriptionLifecycleState MapState(string rawState, bool cancelAtEndOfPeriod)
    {
        // "Pending Cancellation" is a UI label, not a distinct provider state: the subscription
        // stays "active" with cancel_at_end_of_period=true until the scheduled date arrives
        // (confirmed live and via docs.maxio.com). Surface it as its own state here so eShopOnWeb
        // callers don't have to know that provider-level detail.
        if (string.Equals(rawState, "active", StringComparison.OrdinalIgnoreCase) && cancelAtEndOfPeriod)
        {
            return SubscriptionLifecycleState.PendingCancellation;
        }

        return rawState.ToLowerInvariant() switch
        {
            "active" => SubscriptionLifecycleState.Active,
            "trialing" => SubscriptionLifecycleState.Trialing,
            "past_due" => SubscriptionLifecycleState.PastDue,
            "on_hold" => SubscriptionLifecycleState.OnHold,
            "canceled" => SubscriptionLifecycleState.Canceled,
            "expired" => SubscriptionLifecycleState.Expired,
            "trial_ended" => SubscriptionLifecycleState.TrialEnded,
            "unpaid" => SubscriptionLifecycleState.Unpaid,
            "awaiting_signup" or "awaiting_signup_date" => SubscriptionLifecycleState.AwaitingSignup,
            _ => SubscriptionLifecycleState.Other
        };
    }

    // --- HTTP plumbing ---

    private Task<string> GetAsync(string url, CancellationToken cancellationToken) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Get, url), cancellationToken);

    private Task<string> PostAsync<T>(string url, T payload, CancellationToken cancellationToken) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(payload) }, cancellationToken);

    private Task<string> PutAsync<T>(string url, T payload, CancellationToken cancellationToken) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent(payload) }, cancellationToken);

    private Task<string> DeleteAsync<T>(string url, T payload, CancellationToken cancellationToken) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Delete, url) { Content = JsonContent(payload) }, cancellationToken);

    /// <summary>
    /// Sends the request and returns its body, normalizing every failure mode - a non-success
    /// status (EnsureSuccessAsync) as well as the provider being unreachable at all (DNS/connect
    /// failure, timeout) - into BillingProviderException. UC1's failure scenarios explicitly
    /// call out "provider unreachable" alongside a rejected call; both must surface as the same
    /// friendly, catchable error to Web/PublicApi callers rather than a raw socket exception.
    /// </summary>
    private async Task<string> SendAsync(Func<HttpRequestMessage> requestFactory, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            using var request = requestFactory();
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException or TimeoutException) && !cancellationToken.IsCancellationRequested)
        {
            // Only wrap client-side failures (unreachable host, HttpClient's own request
            // timeout) - if the caller's own token was canceled, that is a real cancellation,
            // not a billing-provider failure, so it is left to propagate as-is.
            throw new BillingProviderException($"The billing provider could not be reached: {ex.Message}", ex);
        }

        using (response)
        {
            await EnsureSuccessAsync(response, cancellationToken);
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
    }

    private static StringContent JsonContent<T>(T payload)
    {
        var json = JsonSerializer.Serialize(payload, MaxioJson.Options);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new BillingProviderException(MaxioJson.BuildErrorMessage(response.StatusCode, body), response.StatusCode);
    }
}
