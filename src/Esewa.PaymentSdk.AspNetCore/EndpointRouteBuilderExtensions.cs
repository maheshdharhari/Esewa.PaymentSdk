using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.EPay.Models;
using Esewa.PaymentSdk.Intent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Esewa.PaymentSdk.AspNetCore;

/// <summary>
/// Endpoint routing extensions to easily wire up eSewa checkout, callback redirect, and verification endpoints.
/// </summary>
public static class EndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps standardized eSewa endpoints for initiating checkout, handling redirect callbacks, and querying status.
    /// </summary>
    public static RouteGroupBuilder MapEsewaPaymentEndpoints(
        this IEndpointRouteBuilder endpoints,
        string prefix = "/api/payment/esewa",
        Func<EPayVerificationResult, HttpContext, Task<IResult>>? onPaymentVerified = null)
    {
        var group = endpoints.MapGroup(prefix).WithTags("eSewa Payment");

        // 1. Checkout form redirect endpoint
        group.MapPost("/checkout", (
            [FromBody] EPayPaymentRequest request,
            IEPayClient epayClient) =>
        {
            var submission = epayClient.PreparePaymentForm(request);
            return new EPayFormResult(submission);
        })
        .WithName("EsewaCheckout")
        .WithSummary("Generates an auto-submitting ePay checkout form and redirects browser to eSewa.");

        // 2. Mobile intent creation endpoint
        group.MapPost("/intent", (
            [FromBody] EPayPaymentRequest request,
            IEsewaIntentService intentService) =>
        {
            var result = intentService.CreateIntentPayment(request);
            return Results.Ok(result);
        })
        .WithName("EsewaIntent")
        .WithSummary("Generates mobile deep links (esewa:// and Android intent://) with web fallback.");

        // 3. Callback redirect endpoint (handles both success_url and failure_url via GET or POST)
        group.MapMethods("/callback", new[] { "GET", "POST" }, async (
            HttpContext httpContext,
            IEPayClient epayClient,
            CancellationToken cancellationToken) =>
        {
            string? data = httpContext.Request.Query["data"].ToString();
            if (string.IsNullOrWhiteSpace(data) && httpContext.Request.HasFormContentType)
            {
                var form = await httpContext.Request.ReadFormAsync(cancellationToken);
                data = form["data"].ToString();
            }

            if (string.IsNullOrWhiteSpace(data))
            {
                return Results.BadRequest(new { error = "Missing 'data' parameter in callback." });
            }

            var verification = await epayClient.VerifyAndFinalizeAsync(data, cancellationToken);

            if (onPaymentVerified != null)
            {
                return await onPaymentVerified(verification, httpContext);
            }

            return Results.Ok(verification);
        })
        .WithName("EsewaCallback")
        .WithSummary("Decodes callback payload, verifies HMAC signature, checks idempotency, and verifies server status.");

        // 4. Server-to-server status check query endpoint
        group.MapGet("/status/{transactionUuid}", async (
            string transactionUuid,
            [FromQuery] decimal? amount,
            [FromQuery(Name = "total_amount")] decimal? totalAmount,
            [FromQuery] string? productCode,
            IEPayClient epayClient,
            CancellationToken cancellationToken) =>
        {
            decimal queryAmount = totalAmount ?? amount ?? 0m;
            if (queryAmount <= 0)
            {
                return Results.BadRequest(new { error = "Either 'amount' or 'total_amount' query parameter is required and must be greater than zero." });
            }

            var status = await epayClient.CheckStatusAsync(transactionUuid, queryAmount, productCode, cancellationToken);
            return Results.Ok(status);
        })
        .WithName("EsewaStatusCheck")
        .WithSummary("Direct authoritative server-to-server query against eSewa status API.");

        return group;
    }
}
