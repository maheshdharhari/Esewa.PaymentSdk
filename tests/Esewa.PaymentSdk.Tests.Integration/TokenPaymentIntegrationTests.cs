using System.Net;
using System.Text;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.Token;
using Esewa.PaymentSdk.Token.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Integration;

public class TokenPaymentIntegrationTests
{
    private readonly IOptions<EsewaOptions> _options = Options.Create(new EsewaOptions
    {
        Environment = EsewaEnvironment.Sandbox,
        ProductCode = "EPAYTEST",
        SecretKey = "8gBm/:&EnhH.1/q",
        TokenMerchantId = "partner_client_id",
        TokenMerchantPassword = "partner_client_secret"
    });

    [Fact]
    public async Task InquireAsync_SendsBasicAuthAndReturnsInquiryResponse()
    {
        // Arrange
        var jsonResponse = """
        {
            "request_id": "REQ-12345",
            "status": "SUCCESS",
            "account_name": "Ram Sharma",
            "max_limit": 50000.0,
            "currency": "NPR",
            "message": "Account verified"
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonResponse, Encoding.UTF8, "application/json")
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new TokenPaymentClient(httpClient, _options, idempotencyStore, NullLogger<TokenPaymentClient>.Instance);

        // Act
        var result = await client.InquireAsync("REQ-12345");

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.AccountName.Should().Be("Ram Sharma");
        result.MaxLimit.Should().Be(50000.0m);

        handler.RecordedRequests.Should().HaveCount(1);
        var authHeader = handler.RecordedRequests[0].Headers.Authorization;
        authHeader.Should().NotBeNull();
        authHeader!.Scheme.Should().Be("Basic");

        string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(authHeader.Parameter!));
        decoded.Should().Be("partner_client_id:partner_client_secret");
    }

    [Fact]
    public async Task ExecutePaymentAsync_SendsJsonBodyAndBasicAuth_ReturnsSuccessAndMarksIdempotency()
    {
        // Arrange
        var jsonResponse = """
        {
            "status": "SUCCESS",
            "transaction_code": "000998Z",
            "transaction_uuid": "ORD-TOKEN-99",
            "amount": 1500.0,
            "message": "Payment successful"
        }
        """;

        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonResponse, Encoding.UTF8, "application/json")
        });

        var httpClient = new HttpClient(handler);
        var idempotencyStore = new InMemoryIdempotencyStore();
        var client = new TokenPaymentClient(httpClient, _options, idempotencyStore, NullLogger<TokenPaymentClient>.Instance);

        var request = new TokenPaymentRequest
        {
            Token = "tok_cust_abc123",
            Amount = 1500.0m,
            TransactionUuid = "ORD-TOKEN-99"
        };

        // Act
        var result = await client.ExecutePaymentAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.TransactionCode.Should().Be("000998Z");

        bool marked = await idempotencyStore.HasBeenProcessedAsync("ORD-TOKEN-99");
        marked.Should().BeTrue();

        // Attempting second execution should throw EsewaDuplicateTransactionException
        var duplicateAct = () => client.ExecutePaymentAsync(request);
        await duplicateAct.Should().ThrowAsync<EsewaDuplicateTransactionException>();
    }

    [Fact]
    public async Task InquireAsync_WithMissingCredentials_ThrowsValidationException()
    {
        var optionsWithoutCreds = Options.Create(new EsewaOptions
        {
            Environment = EsewaEnvironment.Sandbox,
            TokenMerchantId = null,
            TokenMerchantPassword = null
        });

        var client = new TokenPaymentClient(new HttpClient(), optionsWithoutCreds, new InMemoryIdempotencyStore(), NullLogger<TokenPaymentClient>.Instance);
        var act = () => client.InquireAsync("REQ-123");

        await act.Should().ThrowAsync<EsewaValidationException>()
            .WithMessage("*TokenMerchantId and TokenMerchantPassword must be configured*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task InquireAsync_WithEmptyRequestId_ThrowsValidationException(string? emptyRequestId)
    {
        var client = new TokenPaymentClient(new HttpClient(), _options, new InMemoryIdempotencyStore(), NullLogger<TokenPaymentClient>.Instance);
        var act = () => client.InquireAsync(emptyRequestId!);

        await act.Should().ThrowAsync<EsewaValidationException>()
            .WithMessage("*requestId cannot be empty*");
    }

    [Fact]
    public async Task InquireAsync_WhenGatewayReturns401_ThrowsEsewaApiException()
    {
        var handler = new MockHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("Invalid merchant credentials")
        });

        var client = new TokenPaymentClient(new HttpClient(handler), _options, new InMemoryIdempotencyStore(), NullLogger<TokenPaymentClient>.Instance);
        var act = () => client.InquireAsync("REQ-123");

        var ex = await act.Should().ThrowAsync<EsewaApiException>();
        ex.Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ex.Which.ResponseBody.Should().Be("Invalid merchant credentials");
    }
}
