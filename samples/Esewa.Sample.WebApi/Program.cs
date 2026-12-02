using Esewa.PaymentSdk.AspNetCore;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.EPay.Models;
using Esewa.PaymentSdk.Intent;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Add eSewa Payment SDK using configuration
builder.Services.AddEsewaPaymentSdk(builder.Configuration);

// Add Swagger / OpenAPI for interactive testing
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 1. Map official eSewa standardized endpoints with custom verification logic
app.MapEsewaPaymentEndpoints(
    prefix: "/api/payment/esewa",
    onPaymentVerified: (verification, httpContext) =>
    {
        var logger = httpContext.RequestServices.GetRequiredService<ILogger<Program>>();

        if (verification.IsSuccess)
        {
            logger.LogInformation("Order successfully paid and verified! Transaction UUID: {Uuid}, Code: {Code}, Duplicate: {IsDup}",
                verification.TransactionUuid, verification.TransactionCode, verification.IsDuplicate);

            return Task.FromResult(Results.Ok(new
            {
                status = "PAID",
                message = "Payment successfully verified by eSewa authoritative status check.",
                transactionUuid = verification.TransactionUuid,
                transactionCode = verification.TransactionCode,
                amount = verification.StatusResponse?.TotalAmount ?? verification.CallbackResult?.TotalAmount ?? 0,
                isDuplicateCallback = verification.IsDuplicate
            }));
        }

        logger.LogWarning("Payment verification failed for UUID {Uuid}: {Error}", verification.TransactionUuid, verification.ErrorMessage);
        return Task.FromResult(Results.BadRequest(new
        {
            status = "FAILED",
            message = verification.ErrorMessage,
            transactionUuid = verification.TransactionUuid
        }));
    });

// 2. Interactive sample checkout endpoint: initiates a sample payment of NPR 100
app.MapGet("/api/demo/checkout-demo", ([FromServices] IEPayClient epayClient) =>
{
    var sampleRequest = new EPayPaymentRequest
    {
        Amount = 100m,
        TaxAmount = 13m,
        ProductServiceCharge = 0m,
        ProductDeliveryCharge = 0m,
        TransactionUuid = $"ORDER-{Guid.NewGuid():N}"[..18]
    };

    var submission = epayClient.PreparePaymentForm(sampleRequest);
    return new EPayFormResult(submission, "eSewa Sandbox Payment Demo");
})
.WithName("SampleCheckoutDemo")
.WithSummary("Convenience endpoint: Open this in a browser to test an automatic eSewa Sandbox checkout flow.");

// 3. Mobile intent demonstration endpoint
app.MapGet("/api/demo/intent-demo", ([FromServices] IEsewaIntentService intentService) =>
{
    var sampleRequest = new EPayPaymentRequest
    {
        Amount = 250m,
        TaxAmount = 0m,
        TransactionUuid = $"INTENT-{Guid.NewGuid():N}"[..18]
    };

    var result = intentService.CreateIntentPayment(sampleRequest);
    return Results.Ok(new
    {
        message = "Open deepLinkUrl on mobile with eSewa app installed, or use webFallback if not installed.",
        deepLinkUrl = result.DeepLinkUrl,
        androidIntentUrl = result.AndroidIntentUrl,
        webCheckoutUrl = result.WebFallbackSubmission.CheckoutUrl
    });
})
.WithName("SampleIntentDemo")
.WithSummary("Returns mobile deep link and Android intent URLs for mobile clients.");

app.Run();
