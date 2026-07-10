using System;
using System.Net;
using System.Threading.Tasks;
using BlazorShared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;

namespace Microsoft.eShopWeb.PublicApi.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(httpContext, ex);        
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        if (exception is DuplicateException duplicationException)
        {
            context.Response.StatusCode = (int)HttpStatusCode.Conflict;
            await context.Response.WriteAsync(new ErrorDetails()
            {
                StatusCode = context.Response.StatusCode,
                Message = duplicationException.Message
            }.ToString());
        }
        else if (exception is InvalidSubscriptionTransitionException or StalePlanChangePreviewException)
        {
            // Illegal lifecycle transition or a stale plan-change preview: the caller's request
            // conflicts with the subscription's current state (§UC3/UC4 failure scenarios).
            context.Response.StatusCode = (int)HttpStatusCode.Conflict;
            await context.Response.WriteAsync(new ErrorDetails()
            {
                StatusCode = context.Response.StatusCode,
                Message = exception.Message
            }.ToString());
        }
        else if (exception is BillingProviderException billingProviderException)
        {
            // Certified by the Maxio verification suite: a clean 4xx Maxio itself returned (bad
            // input, unknown resource, illegal state) is forwarded as that same class of status,
            // since it reflects a problem with the request. Anything else - Maxio's own 5xx, the
            // provider being unreachable, or no captured status at all - is a provider-side
            // failure and is reported as a generic, non-leaking 500.
            var isClientError = billingProviderException.ProviderStatusCode is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError;
            context.Response.StatusCode = isClientError
                ? (int)billingProviderException.ProviderStatusCode!.Value
                : (int)HttpStatusCode.InternalServerError;

            await context.Response.WriteAsync(new ErrorDetails()
            {
                StatusCode = context.Response.StatusCode,
                Message = isClientError ? billingProviderException.Message : "An error occurred while processing your request."
            }.ToString());
        }
        else if (exception is ArgumentException)
        {
            // Covers Ardalis.GuardClauses failures (e.g. a zero/negative usage quantity, per
            // UC2's "reject as invalid input before any provider call") - these are caller-input
            // problems, not server failures.
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            await context.Response.WriteAsync(new ErrorDetails()
            {
                StatusCode = context.Response.StatusCode,
                Message = exception.Message
            }.ToString());
        }
        else
        {
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            await context.Response.WriteAsync(new ErrorDetails()
            {
                StatusCode = context.Response.StatusCode,
                Message = exception.Message
            }.ToString());
        }
    }
}
