using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using MediatR;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.ApplicationCore.IntegrationEvents;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.Services;

/// <summary>
/// Orchestrates the billing client to implement UC1-UC4 (mirrors OrderService): validates
/// transitions, calls IBillingClient, and publishes the corresponding best-effort MediatR
/// notification (§2.5) after each successful provider call. Holds no persisted state - the
/// billing provider is the system of record (§8's "stateless mapping" decision).
/// </summary>
public class SubscriptionService : ISubscriptionService
{
    private readonly IBillingClient _billingClient;
    private readonly IMeteredComponentValidator _meteredComponentValidator;
    private readonly IPublisher _publisher;
    private readonly IAppLogger<SubscriptionService> _logger;

    public SubscriptionService(
        IBillingClient billingClient,
        IMeteredComponentValidator meteredComponentValidator,
        IPublisher publisher,
        IAppLogger<SubscriptionService> logger)
    {
        _billingClient = billingClient;
        _meteredComponentValidator = meteredComponentValidator;
        _publisher = publisher;
        _logger = logger;
    }

    public Task<IReadOnlyList<BillingPlan>> ListPlansAsync(CancellationToken cancellationToken = default) =>
        _billingClient.ListPlansAsync(cancellationToken);

    public async Task<Subscription> SubscribeAsync(string userReference, string email, string productHandle, CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrEmpty(userReference, nameof(userReference));
        Guard.Against.NullOrEmpty(email, nameof(email));
        Guard.Against.NullOrEmpty(productHandle, nameof(productHandle));

        var plan = await _billingClient.FindPlanAsync(productHandle, cancellationToken)
            ?? throw new BillingProviderException($"Configured plan handle '{productHandle}' does not resolve against the billing provider. Verify the sandbox seed (UC0) and configuration.");

        var (firstName, lastName) = DeriveNameFromEmail(email);
        var customer = await _billingClient.EnsureCustomerAsync(userReference, email, firstName, lastName, cancellationToken);

        var existingSubscriptions = await _billingClient.ListSubscriptionsAsync(customer.Reference, cancellationToken);
        var existingEnrollment = existingSubscriptions.FirstOrDefault(s => s.IsEnrolled);
        if (existingEnrollment is not null)
        {
            _logger.LogInformation(
                "User {0} already has an enrolled subscription {1}; returning the existing enrollment instead of creating a duplicate.",
                userReference, existingEnrollment.ProviderSubscriptionId);
            return existingEnrollment;
        }

        var subscription = await _billingClient.CreateSubscriptionAsync(customer.Reference, plan.Handle, cancellationToken);

        await PublishBestEffortAsync(new SubscriptionActivated(userReference, subscription.ProviderSubscriptionId, subscription.ProductHandle), cancellationToken);

        return subscription;
    }

    public async Task<Subscription?> GetSubscriptionForUserAsync(string userReference, CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrEmpty(userReference, nameof(userReference));

        var customer = await _billingClient.FindCustomerAsync(userReference, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        var subscriptions = await _billingClient.ListSubscriptionsAsync(customer.Reference, cancellationToken);
        return subscriptions.OrderByDescending(s => s.ProviderSubscriptionId).FirstOrDefault();
    }

    public async Task<UsageReport> RecordUsageAsync(string userReference, int quantity, string? memo, CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrEmpty(userReference, nameof(userReference));
        Guard.Against.NegativeOrZero(quantity, nameof(quantity));

        if (!await _meteredComponentValidator.EnsureValidAsync(cancellationToken))
        {
            throw new BillingProviderException("The configured metered component does not resolve to a metered-kind component on the billing provider. Fix the sandbox seed (UC0) before recording usage.");
        }

        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        if (!subscription.IsEnrolled)
        {
            throw new BillingProviderException($"User '{userReference}' has no active subscription (current state: {subscription.State}); usage cannot be recorded.");
        }

        var usage = await _billingClient.RecordUsageAsync(subscription.ProviderSubscriptionId, quantity, memo, cancellationToken);

        ComponentUsageSummary? periodToDateUsage = null;
        try
        {
            periodToDateUsage = await _billingClient.GetComponentUsageAsync(subscription.ProviderSubscriptionId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "Usage was recorded for subscription {0} but reading back the period-to-date total failed: {1}",
                subscription.ProviderSubscriptionId, ex.Message);
        }

        return new UsageReport(usage, periodToDateUsage);
    }

    public async Task<ComponentUsageSummary> GetUsageSummaryAsync(string userReference, CancellationToken cancellationToken = default)
    {
        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        return await _billingClient.GetComponentUsageAsync(subscription.ProviderSubscriptionId, cancellationToken);
    }

    public async Task<PlanChangePreview> PreviewPlanChangeAsync(string userReference, string targetProductHandle, PlanChangeTiming timing, CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrEmpty(targetProductHandle, nameof(targetProductHandle));

        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        if (!subscription.IsEnrolled)
        {
            throw new InvalidSubscriptionTransitionException(subscription.State, "change plan");
        }

        if (string.Equals(subscription.ProductHandle, targetProductHandle, StringComparison.OrdinalIgnoreCase))
        {
            throw new BillingProviderException("The target plan is the same as the current plan.");
        }

        var targetPlan = await _billingClient.FindPlanAsync(targetProductHandle, cancellationToken)
            ?? throw new BillingProviderException($"Target plan handle '{targetProductHandle}' does not resolve against the billing provider. Verify the sandbox seed (UC0).");

        int proratedAdjustmentInCents, chargeInCents, paymentDueInCents, creditAppliedInCents;
        if (timing == PlanChangeTiming.ApplyNowWithProration)
        {
            var amounts = await _billingClient.PreviewProratedPlanChangeAsync(subscription.ProviderSubscriptionId, targetProductHandle, cancellationToken);
            proratedAdjustmentInCents = amounts.ProratedAdjustmentInCents;
            chargeInCents = amounts.ChargeInCents;
            paymentDueInCents = amounts.PaymentDueInCents;
            creditAppliedInCents = amounts.CreditAppliedInCents;
        }
        else
        {
            // At-next-renewal carries no proration: nothing is charged now, and the target
            // plan's full list price applies starting the next period.
            proratedAdjustmentInCents = 0;
            chargeInCents = targetPlan.PriceInCents;
            paymentDueInCents = 0;
            creditAppliedInCents = 0;
        }

        var token = ComputePreviewToken(subscription.ProviderSubscriptionId, targetProductHandle, timing, proratedAdjustmentInCents, chargeInCents, paymentDueInCents, creditAppliedInCents);

        return new PlanChangePreview(subscription.ProviderSubscriptionId, targetProductHandle, timing, proratedAdjustmentInCents, chargeInCents, paymentDueInCents, creditAppliedInCents, token);
    }

    public async Task<Subscription> CommitPlanChangeAsync(string userReference, string targetProductHandle, PlanChangeTiming timing, string previewToken, CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrEmpty(previewToken, nameof(previewToken));

        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);

        // Re-derive a fresh preview and compare tokens: rejects the commit if pricing or the
        // proration basis changed since the customer last saw a preview (§UC3 failure scenarios).
        var freshPreview = await PreviewPlanChangeAsync(userReference, targetProductHandle, timing, cancellationToken);
        if (!string.Equals(freshPreview.PreviewToken, previewToken, StringComparison.Ordinal))
        {
            throw new StalePlanChangePreviewException(targetProductHandle);
        }

        var updated = await _billingClient.CommitPlanChangeAsync(subscription.ProviderSubscriptionId, targetProductHandle, timing, cancellationToken);

        await PublishBestEffortAsync(new SubscriptionPlanChanged(userReference, updated.ProviderSubscriptionId, subscription.ProductHandle, targetProductHandle, timing), cancellationToken);

        return updated;
    }

    public async Task<Subscription> PauseAsync(string userReference, CancellationToken cancellationToken = default)
    {
        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        if (subscription.State is not (SubscriptionLifecycleState.Active or SubscriptionLifecycleState.Trialing))
        {
            throw new InvalidSubscriptionTransitionException(subscription.State, "pause");
        }

        var updated = await _billingClient.PauseAsync(subscription.ProviderSubscriptionId, cancellationToken);
        await PublishStateChangedAsync(userReference, subscription.State, updated, cancellationToken);
        return updated;
    }

    public async Task<Subscription> ResumeAsync(string userReference, CancellationToken cancellationToken = default)
    {
        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        if (subscription.State != SubscriptionLifecycleState.OnHold)
        {
            throw new InvalidSubscriptionTransitionException(subscription.State, "resume");
        }

        var updated = await _billingClient.ResumeAsync(subscription.ProviderSubscriptionId, cancellationToken);
        await PublishStateChangedAsync(userReference, subscription.State, updated, cancellationToken);
        return updated;
    }

    public async Task<Subscription> CancelAsync(string userReference, CancelTiming timing, string? reason, CancellationToken cancellationToken = default)
    {
        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        if (subscription.State is SubscriptionLifecycleState.Canceled or SubscriptionLifecycleState.Expired)
        {
            throw new InvalidSubscriptionTransitionException(subscription.State, "cancel");
        }

        if (timing == CancelTiming.EndOfPeriod && subscription.State == SubscriptionLifecycleState.PastDue)
        {
            // Past-due subscriptions can only be canceled immediately (§UC4 lifecycle research).
            throw new InvalidSubscriptionTransitionException(subscription.State, "cancel at the end of the period");
        }

        if (timing == CancelTiming.EndOfPeriod && subscription.State == SubscriptionLifecycleState.PendingCancellation)
        {
            // Already pending cancellation - surface the provider's existing schedule rather
            // than reporting this request as newly applied (§UC4 failure scenarios).
            return subscription;
        }

        var updated = await _billingClient.CancelAsync(subscription.ProviderSubscriptionId, timing, reason, cancellationToken);
        await PublishStateChangedAsync(userReference, subscription.State, updated, cancellationToken);
        return updated;
    }

    public async Task<Subscription> ReactivateAsync(string userReference, CancellationToken cancellationToken = default)
    {
        var subscription = await RequireSubscriptionAsync(userReference, cancellationToken);
        if (subscription.State is not (SubscriptionLifecycleState.Canceled or SubscriptionLifecycleState.Unpaid or SubscriptionLifecycleState.TrialEnded))
        {
            throw new InvalidSubscriptionTransitionException(subscription.State, "reactivate");
        }

        var updated = await _billingClient.ReactivateAsync(subscription.ProviderSubscriptionId, cancellationToken);
        await PublishStateChangedAsync(userReference, subscription.State, updated, cancellationToken);
        return updated;
    }

    private async Task<Subscription> RequireSubscriptionAsync(string userReference, CancellationToken cancellationToken)
    {
        Guard.Against.NullOrEmpty(userReference, nameof(userReference));
        return await GetSubscriptionForUserAsync(userReference, cancellationToken)
            ?? throw new BillingProviderException($"User '{userReference}' has no subscription on file.");
    }

    private async Task PublishStateChangedAsync(string userReference, SubscriptionLifecycleState oldState, Subscription updated, CancellationToken cancellationToken)
    {
        await PublishBestEffortAsync(new SubscriptionStateChanged(userReference, updated.ProviderSubscriptionId, oldState, updated.State), cancellationToken);
    }

    private async Task PublishBestEffortAsync(INotification notification, CancellationToken cancellationToken)
    {
        try
        {
            await _publisher.Publish(notification, cancellationToken);
        }
        catch (Exception ex)
        {
            // Best-effort, in-process eventing (§2.5): the provider call already succeeded, so a
            // handler failure is logged and swallowed rather than surfaced as an operation failure.
            _logger.LogWarning("Failed to publish {0} notification: {1}", notification.GetType().Name, ex.Message);
        }
    }

    /// <summary>
    /// eShopOnWeb's ApplicationUser carries no first/last name - only the username/email
    /// reference - but Maxio's customer record requires both. Derives something reasonable from
    /// the email's local part rather than asking for a name the rest of the app never collects.
    /// </summary>
    private static (string FirstName, string LastName) DeriveNameFromEmail(string email)
    {
        var localPart = email.Split('@', 2)[0];
        return (localPart, "eShopOnWeb Customer");
    }

    private static string ComputePreviewToken(long subscriptionId, string targetProductHandle, PlanChangeTiming timing, int proratedAdjustmentInCents, int chargeInCents, int paymentDueInCents, int creditAppliedInCents)
    {
        var payload = $"{subscriptionId}|{targetProductHandle}|{timing}|{proratedAdjustmentInCents}|{chargeInCents}|{paymentDueInCents}|{creditAppliedInCents}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}
