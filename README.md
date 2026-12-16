# <img src="docs/esewa-logo-dark.png" alt="Esewa.PaymentSdk Logo" height="36" align="center" /> Esewa.PaymentSdk for .NET

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%2010.0-purple.svg)](https://dotnet.microsoft.com/)
[![NuGet](https://img.shields.io/nuget/v/Esewa.PaymentSdk.AspNetCore)](https://www.nuget.org/packages/Esewa.PaymentSdk.AspNetCore/)

📖 **Documentation:** [Esewa.PaymentSdk — .NET Documentation (v1.0.0)](https://esewa.maheshyadav.com.np/)

A modular, production-grade .NET class library and ASP.NET Core SDK for integrating **eSewa Payment Gateway** ([developer.esewa.com.np](https://developer.esewa.com.np/)), Nepal's leading digital wallet and payment service.

Built strictly against official eSewa specifications with zero invented APIs, multi-targeting `.NET 8` and `.NET 10 LTS`, equipped with timing-attack resistant cryptography, automated idempotency tracking, resilient HTTP retry policies, sensitive logging sanitization, and comprehensive test coverage.

---

## 📦 Packages & Architecture

```
Esewa.PaymentSdk/
├── src/
│   ├── Esewa.PaymentSdk.Core            # Cryptography (HMAC-SHA256), Options, Enums, Exceptions, Sanitization, Idempotency
│   ├── Esewa.PaymentSdk.EPay            # ePay v2 Checkout Form builder, Base64 Callback decoding, Server-to-Server status verification
│   ├── Esewa.PaymentSdk.Intent          # Mobile deep linking (esewa:// and Android intent://) with web fallback
│   ├── Esewa.PaymentSdk.Token           # Partner Token inquiry and Token payment direct execution
│   └── Esewa.PaymentSdk.AspNetCore      # Dependency injection, Minimal API endpoints, EPayFormResult, Action filters
├── tests/
│   ├── Esewa.PaymentSdk.Tests.Unit      # Unit tests for signatures, test vectors, tamper resistance, models
│   └── Esewa.PaymentSdk.Tests.Integration # Mocked HTTP gateway responses, retry policies, server status checks
├── samples/
│   └── Esewa.Sample.WebApi              # Runnable ASP.NET Core Web API sample with interactive Swagger
└── docs/
    ├── API_COVERAGE_MATRIX.md           # Implementation status vs official developer docs
    ├── OFFICIAL_API_REFERENCE.md        # Endpoints, schemas, payloads, headers
    ├── TRANSACTION_FLOWS.md             # Sequence diagrams & status state machines
    ├── SECURITY_REQUIREMENTS.md         # Constant-time comparison, secret isolation, idempotency
    └── UNSUPPORTED_OR_UNVERIFIED_FEATURES.md # Explicit documentation of merchant-restricted / out-of-scope features
```

---

## 🚀 Quickstart

### 1. Install via NuGet
```shell
dotnet add package Esewa.PaymentSdk.AspNetCore
```

### 2. Configure `appsettings.json`
```json
{
  "Esewa": {
    "Environment": "Sandbox",
    "ProductCode": "EPAYTEST",
    "SecretKey": "8gBm/:&EnhH.1/q",
    "SuccessUrl": "https://yourdomain.com/api/payment/esewa/callback",
    "FailureUrl": "https://yourdomain.com/api/payment/esewa/callback",
    "TimeoutSeconds": 30,
    "MaxRetryCount": 3
  }
}
```

### 3. Register Services in `Program.cs`
```csharp
using Esewa.PaymentSdk.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Register all eSewa SDK services and typed HTTP clients
builder.Services.AddEsewaPaymentSdk(builder.Configuration);

var app = builder.Build();

// Map standardized eSewa endpoints (/checkout, /callback, /status, /intent)
app.MapEsewaPaymentEndpoints("/api/payment/esewa", async (verification, httpContext) =>
{
    if (verification.IsSuccess)
    {
        // 1. Transaction signature is verified in constant-time
        // 2. Authoritative server-to-server check confirmed status == COMPLETE
        // 3. Idempotency recorded (duplicate callbacks are safely flagged)
        
        string orderId = verification.TransactionUuid;
        string refId = verification.TransactionCode;
        
        // Fulfill your order here!
        return Results.Ok(new { message = "Order fulfilled!", orderId, refId });
    }

    return Results.BadRequest(new { error = verification.ErrorMessage });
});

app.Run();
```

---

## 💳 Usage Scenarios

### Scenario A: Initiate Web ePay Checkout Form
```csharp
app.MapPost("/order/pay", (OrderModel order, IEPayClient epayClient) =>
{
    var paymentRequest = new EPayPaymentRequest
    {
        Amount = order.Subtotal,
        TaxAmount = order.VatAmount,
        ProductServiceCharge = 0,
        ProductDeliveryCharge = order.ShippingFee,
        TransactionUuid = $"ORDER-{order.Id}"
    };

    var formSubmission = epayClient.PreparePaymentForm(paymentRequest);
    
    // Automatically renders self-submitting HTML form directly to the browser
    return new EPayFormResult(formSubmission);
});
```

### Scenario B: Mobile App Deep Link (Intent)
For React Native, Flutter, MAUI, or Mobile Web:
```csharp
app.MapPost("/order/mobile-intent", (OrderModel order, IEsewaIntentService intentService) =>
{
    var request = new EPayPaymentRequest
    {
        Amount = order.Total,
        TransactionUuid = $"MOB-{order.Id}"
    };

    var intent = intentService.CreateIntentPayment(request);

    return Results.Ok(new
    {
        deepLink = intent.DeepLinkUrl,       // esewa://epay/main?...
        androidIntent = intent.AndroidIntentUrl, // intent://epay/main?...#Intent;package=com.f1soft.esewa;end
        webFallbackUrl = intent.WebFallbackSubmission.CheckoutUrl
    });
});
```

### Scenario C: Authoritative Server-to-Server Verification
Never mark an order as paid based solely on client-side redirect parameters!
```csharp
app.MapGet("/order/verify/{uuid}", async (string uuid, decimal amount, IEPayClient epayClient) =>
{
    EPayStatusResponse response = await epayClient.CheckStatusAsync(uuid, amount);

    if (response.IsSuccess) // status == COMPLETE
    {
        return Results.Ok(new { status = "PAID", refId = response.RefId });
    }

    return Results.BadRequest(new { status = response.Status.ToString() });
});
```

### Scenario D: One-Step Combined Verification Pipeline
```csharp
app.MapGet("/callback", async (string data, IEPayClient epayClient) =>
{
    // Decodes base64, verifies HMAC signature, checks idempotency store,
    // queries eSewa server status, and commits to idempotency store upon success
    var result = await epayClient.VerifyAndFinalizeAsync(data);

    if (result.IsSuccess)
    {
        // Safe to transition order state
    }
});
```

---

## 🔒 Security & Best Practices

1. **Timing-Attack Resistance**: Signature validation uses `CryptographicOperations.FixedTimeEquals` to prevent execution time leakage attacks.
2. **Canonical Message Sequencing**: Fields strictly adhere to `signed_field_names` without cultural decimal formatting variations (`CultureInfo.InvariantCulture`).
3. **Sensitive Logging Sanitization**: Outbound HTTP requests, headers, and payloads automatically redact `secret_key`, passwords, OTPs, and tokens via `EsewaLoggingDelegatingHandler`.
4. **Idempotency Defense**: Built-in `IIdempotencyStore` guarantees double callbacks or page refreshes do not double-fulfill purchases.

---

## 🧪 Testing

Run all unit and integration tests across target frameworks (`net8.0` and `net10.0`):
```shell
dotnet test sdk/Esewa.PaymentSdk/Esewa.PaymentSdk.sln
```

### Default Sandbox (UAT) Test Credentials

> [!NOTE]
> These credentials are intended for the testing/development environment only. Do not use test credentials in production.

#### Merchant & SDK Integration Credentials
| Key | Test Value |
| :--- | :--- |
| **Merchant ID / Service Code** | `EPAYTEST` |
| **Secret Key** | `8gBm/:&EnhH.1/q` |
| **SDK `client_id`** | `JB0BBQ4aD0UqIThFJwAKBgAXEUkEGQUBBAwdOgABHD4DChwUAB0R` |
| **SDK `client_secret`** | `BhwIWQQADhIYSxILExMcAgFXFhcOBwAKBgAXEQ==` |

#### Registered Sandbox User Credentials
| Key | Test Value |
| :--- | :--- |
| **eSewa ID** | `9806800001` / `9806800002` / `9806800003` / `9806800004` / `9806800005` |
| **Password** | `Nepal@123` |
| **MPIN** | `1122` *(for application only)* |
| **Token / OTP** | `123456` |
