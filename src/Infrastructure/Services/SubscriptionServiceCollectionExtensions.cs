using System;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Services;
using Microsoft.eShopWeb.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Microsoft.eShopWeb.Infrastructure.Services;

/// <summary>
/// Registers the subscription module's provider-agnostic service and its single Maxio seam
/// (§2.1, §4.3). Lives in Infrastructure - rather than either host's own composition root - so
/// the Web and PublicApi hosts (which do not reference each other) both wire up the exact same
/// typed HttpClient without duplicating the base-URL/auth-header logic.
/// </summary>
public static class SubscriptionServiceCollectionExtensions
{
    public static IServiceCollection AddMaxioSubscriptionServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MaxioSettings>(configuration.GetSection("Maxio"));

        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddSingleton<IMeteredComponentValidator, MeteredComponentValidator>();

        // The BaseAddress is resolved from configuration (explicit Maxio:BaseUrl wins verbatim,
        // else derived from Subdomain + region) so the identical build can target production, a
        // dev/sandbox tenant, or a local mock server purely through configuration (§2.3/§4.3).
        // Do NOT hardcode the host here - ResolveBaseUrl() is the one place retargeting happens.
        services.AddHttpClient<IBillingClient, MaxioBillingClient>((sp, http) =>
        {
            var settings = sp.GetRequiredService<IOptions<MaxioSettings>>().Value;
            http.BaseAddress = settings.ResolveBaseUrl();
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{settings.ApiKey}:x"));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        });

        return services;
    }
}
