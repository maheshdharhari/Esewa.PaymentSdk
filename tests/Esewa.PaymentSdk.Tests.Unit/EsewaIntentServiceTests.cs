using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.EPay.Models;
using Esewa.PaymentSdk.Intent;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EsewaIntentServiceTests
{
    [Fact]
    public void CreateIntentPayment_GeneratesCustomSchemeAndAndroidIntentWithWebFallback()
    {
        // Arrange
        var options = Options.Create(new EsewaOptions
        {
            Environment = EsewaEnvironment.Sandbox,
            ProductCode = "EPAYTEST",
            SecretKey = "8gBm/:&EnhH.1/q",
            SuccessUrl = "https://example.com/success",
            FailureUrl = "https://example.com/failure"
        });

        var signatureService = new HmacSha256SignatureService();
        var idempotencyStore = new InMemoryIdempotencyStore();
        var httpClient = new HttpClient();
        var epayClient = new EPayClient(httpClient, options, signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        var service = new EsewaIntentService(epayClient, NullLogger<EsewaIntentService>.Instance);

        var request = new EPayPaymentRequest
        {
            Amount = 150m,
            TransactionUuid = "INTENT-TX-001"
        };

        // Act
        var result = service.CreateIntentPayment(request);

        // Assert
        result.Should().NotBeNull();
        result.TransactionUuid.Should().Be("INTENT-TX-001");
        result.DeepLinkUrl.Should().StartWith("esewa://epay/main?");
        result.DeepLinkUrl.Should().Contain("transaction_uuid=INTENT-TX-001");
        result.DeepLinkUrl.Should().Contain("total_amount=150");

        result.AndroidIntentUrl.Should().StartWith("intent://epay/main?");
        result.AndroidIntentUrl.Should().Contain("#Intent;scheme=esewa;package=com.f1soft.esewa;end");

        result.WebFallbackSubmission.Should().NotBeNull();
        result.WebFallbackSubmission.CheckoutUrl.Should().Be(EsewaEndpoints.SandboxEPayCheckoutFormUrl);
    }
}
