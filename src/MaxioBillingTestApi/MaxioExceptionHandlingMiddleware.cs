using System.Net;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;

namespace MaxioBillingTestApi;

/// <summary>
/// Maps BillingProviderException to an HTTP response using the status Maxio itself returned
/// (captured on the exception - see BillingProviderException.ProviderStatusCode): a clean 4xx
/// from Maxio (bad input, unknown resource, illegal state) is forwarded as the same class of
/// status, since that reflects a problem with the request. Anything else - Maxio's own 5xx,
/// the provider being unreachable, a malformed response body, or any other unexpected failure -
/// is this API's own server-side failure and is reported as a generic, non-leaking 500; none of
/// those carry a clean caller-actionable status or message to forward.
/// </summary>
public class MaxioExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public MaxioExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BillingProviderException ex) when (IsClientError(ex.ProviderStatusCode))
        {
            await WriteErrorAsync(context, (int)ex.ProviderStatusCode!.Value, ex.Message);
        }
        catch (Exception)
        {
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    private static bool IsClientError(HttpStatusCode? statusCode) =>
        statusCode is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError;

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
}
