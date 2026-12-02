using System.Net;
using System.Text;
using System.Text.Json;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.EPay.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Integration;

public class EPayIntegrationTests
{
    private readonly IOptions<EsewaOptions> _options = Options.Create(new EsewaOptions
    {
        Environment = EsewaEnvironment.Sandbox,
        ProductCode = "EPAYTEST",
        SecretKey = "8gBm/:&EnhH.1/q",
        SuccessUrl = "https://merchant.example.com/success",
        FailureUrl = "https://merchant.example.com/failure"
    });

    private readonly HmacSha256SignatureService _signatureService = new();

    [Fact]
    public async Task CheckStatusAsync_WhenGatewayReturnsTransactionCodeInsteadOfRefId_ResolvesEffectiveRefId()
    {
        // Arrange
        var jsonResponse = """
        {
            "product_code": "EPAYTEST",
            "transaction_uuid": "ORD-ALT-CODE",
            "total_amount": 750.0,
            "status": "COMPLETE",
            "transaction_code": "TX-ALT-999"
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonResponse, Encoding.UTF8, "application/json")
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(httpClient, _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        // Act
        var result = await client.CheckStatusAsync("ORD-ALT-CODE", 750.0m);

        // Assert
        result.Status.Should().Be(EsewaPaymentStatus.Complete);
        result.TransactionCode.Should().Be("TX-ALT-999");
        result.EffectiveRefId.Should().Be("TX-ALT-999");
    }

    [Fact]
    public async Task CheckStatusAsync_WhenGatewayReturnsComplete_ReturnsCompleteResponse()
    {
        // Arrange
        var jsonResponse = """
        {
            "product_code": "EPAYTEST",
            "transaction_uuid": "ORD-123",
            "total_amount": 1000.0,
            "status": "COMPLETE",
            "ref_id": "000741X"
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonResponse, Encoding.UTF8, "application/json")
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(httpClient, _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        // Act
        var result = await client.CheckStatusAsync("ORD-123", 1000.0m);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(EsewaPaymentStatus.Complete);
        result.IsSuccess.Should().BeTrue();
        result.RefId.Should().Be("000741X");
        result.TotalAmount.Should().Be(1000.0m);

        handler.RecordedRequests.Should().HaveCount(1);
        handler.RecordedRequests[0].RequestUri!.ToString().Should().Contain("transaction_uuid=ORD-123");
    }

    [Fact]
    public async Task CheckStatusAsync_WhenGatewayReturnsNotFound_ReturnsNotFoundStatus()
    {
        // Arrange
        var jsonResponse = """
        {
            "product_code": "EPAYTEST",
            "transaction_uuid": "NONEXISTENT-UUID",
            "total_amount": 500.0,
            "status": "NOT_FOUND",
            "ref_id": null
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonResponse, Encoding.UTF8, "application/json")
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(httpClient, _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        // Act
        var result = await client.CheckStatusAsync("NONEXISTENT-UUID", 500.0m);

        // Assert
        result.Status.Should().Be(EsewaPaymentStatus.NotFound);
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task CheckStatusAsync_WhenGatewayFailsWith500_RetriesAndRecoversOnSecondAttempt()
    {
        // Arrange
        int callCount = 0;
        var handler = new MockHttpMessageHandler(req =>
        {
            callCount++;
            if (callCount == 1)
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("Gateway transient failure")
                };
            }

            var successJson = """
            {
                "product_code": "EPAYTEST",
                "transaction_uuid": "ORD-RETRY",
                "total_amount": 200.0,
                "status": "COMPLETE",
                "ref_id": "RETRY-001"
            }
            """;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(successJson, Encoding.UTF8, "application/json")
            };
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(httpClient, _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        // Act
        var result = await client.CheckStatusAsync("ORD-RETRY", 200.0m);

        // Assert
        result.Status.Should().Be(EsewaPaymentStatus.Complete);
        result.RefId.Should().Be("RETRY-001");
        callCount.Should().Be(2); // Retried once and succeeded
    }

    [Fact]
    public async Task VerifyAndFinalizeAsync_WithValidCallbackAndCompleteStatus_VerifiesAndMarksIdempotent()
    {
        // Arrange
        const string secretKey = "8gBm/:&EnhH.1/q";
        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";
        string canonical = "transaction_code=000741X,status=COMPLETE,total_amount=500,transaction_uuid=ORD-VERIFY-1,product_code=EPAYTEST,signed_field_names=" + signedFieldNames;
        string signature = _signatureService.GenerateSignature(canonical, secretKey);

        var callbackDict = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE",
            ["total_amount"] = "500",
            ["transaction_uuid"] = "ORD-VERIFY-1",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = signedFieldNames,
            ["signature"] = signature
        };

        string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(callbackDict)));

        var serverStatusJson = """
        {
            "product_code": "EPAYTEST",
            "transaction_uuid": "ORD-VERIFY-1",
            "total_amount": 500.0,
            "status": "COMPLETE",
            "ref_id": "000741X"
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(serverStatusJson, Encoding.UTF8, "application/json")
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(httpClient, _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        // Act
        var verification = await client.VerifyAndFinalizeAsync(base64Data);

        // Assert
        verification.IsSuccess.Should().BeTrue();
        verification.IsDuplicate.Should().BeFalse();
        verification.TransactionUuid.Should().Be("ORD-VERIFY-1");
        verification.TransactionCode.Should().Be("000741X");

        // Verify that it is now marked in idempotency store
        bool isMarked = await idempotencyStore.HasBeenProcessedAsync("ORD-VERIFY-1");
        isMarked.Should().BeTrue();

        // Second call with same callback data should detect duplicate without making another server call
        var duplicateVerification = await client.VerifyAndFinalizeAsync(base64Data);
        duplicateVerification.IsSuccess.Should().BeTrue();
        duplicateVerification.IsDuplicate.Should().BeTrue();
        handler.RecordedRequests.Should().HaveCount(1); // No second HTTP call was made
    }

    [Fact]
    public async Task VerifyAndFinalizeAsync_WithTamperedSignature_FailsImmediatelyWithoutCallingServer()
    {
        // Arrange
        var callbackDict = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE",
            ["total_amount"] = "500",
            ["transaction_uuid"] = "ORD-TAMPERED",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names",
            ["signature"] = "BAD_TAMPERED_SIGNATURE=="
        };

        string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(callbackDict)));

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK));
        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(httpClient, _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        // Act
        var verification = await client.VerifyAndFinalizeAsync(base64Data);

        // Assert
        verification.IsSuccess.Should().BeFalse();
        verification.ErrorMessage.Should().Contain("signature verification failed");
        handler.RecordedRequests.Should().BeEmpty(); // Did not make server call
    }

    [Fact]
    public async Task CheckStatusAsync_WithEmptyTransactionUuid_ThrowsValidationException()
    {
        var client = new EPayClient(new HttpClient(), _options, _signatureService, new InMemoryIdempotencyStore(), NullLogger<EPayClient>.Instance);
        var act = () => client.CheckStatusAsync("", 100m);

        await act.Should().ThrowAsync<EsewaValidationException>()
            .WithMessage("*transactionUuid cannot be empty*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public async Task CheckStatusAsync_WithInvalidTotalAmount_ThrowsValidationException(decimal invalidAmount)
    {
        var client = new EPayClient(new HttpClient(), _options, _signatureService, new InMemoryIdempotencyStore(), NullLogger<EPayClient>.Instance);
        var act = () => client.CheckStatusAsync("ORD-UUID", invalidAmount);

        await act.Should().ThrowAsync<EsewaValidationException>()
            .WithMessage("*totalAmount must be greater than zero*");
    }

    [Fact]
    public async Task CheckStatusAsync_WhenGatewayPersistentlyFailsWith500_ThrowsEsewaApiExceptionAfterRetries()
    {
        int callCount = 0;
        var handler = new MockHttpMessageHandler(_ =>
        {
            callCount++;
            return new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("Persistent server outage")
            };
        });

        var client = new EPayClient(new HttpClient(handler), _options, _signatureService, new InMemoryIdempotencyStore(), NullLogger<EPayClient>.Instance);
        var act = () => client.CheckStatusAsync("ORD-FAIL", 100m);

        var ex = await act.Should().ThrowAsync<EsewaApiException>()
            .WithMessage("*InternalServerError*");

        ex.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        // 1 initial + 3 retries = 4 calls total
        callCount.Should().Be(4);
    }

    [Fact]
    public async Task VerifyAndFinalizeAsync_WhenServerReturnsCanceled_ReturnsFailureResultWithoutMarkingIdempotency()
    {
        const string secretKey = "8gBm/:&EnhH.1/q";
        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";
        string canonical = "transaction_code=000741X,status=CANCELED,total_amount=500,transaction_uuid=ORD-CANCELED,product_code=EPAYTEST,signed_field_names=" + signedFieldNames;
        string signature = _signatureService.GenerateSignature(canonical, secretKey);

        var callbackDict = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "CANCELED",
            ["total_amount"] = "500",
            ["transaction_uuid"] = "ORD-CANCELED",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = signedFieldNames,
            ["signature"] = signature
        };

        string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(callbackDict)));

        var serverStatusJson = """
        {
            "product_code": "EPAYTEST",
            "transaction_uuid": "ORD-CANCELED",
            "total_amount": 500.0,
            "status": "CANCELED",
            "ref_id": "000741X"
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(serverStatusJson, Encoding.UTF8, "application/json")
        });

        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new EPayClient(new HttpClient(handler), _options, _signatureService, idempotencyStore, NullLogger<EPayClient>.Instance);

        var result = await client.VerifyAndFinalizeAsync(base64Data);

        result.IsSuccess.Should().BeFalse();
        result.Status.Should().Be(EsewaPaymentStatus.Canceled);
        result.ErrorMessage.Should().Contain("non-success status: Canceled");

        bool marked = await idempotencyStore.HasBeenProcessedAsync("ORD-CANCELED");
        marked.Should().BeFalse();
    }
}
