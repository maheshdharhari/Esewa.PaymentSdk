using System.Text.Json;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay.Models;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EPayStatusResponseTests
{
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void TotalAmount_WithJsonNumber_ParsesCorrectly()
    {
        string json = """{"total_amount": 1500.50, "status": "COMPLETE"}""";
        var response = JsonSerializer.Deserialize<EPayStatusResponse>(json, _jsonOptions);

        response.Should().NotBeNull();
        response!.TotalAmount.Should().Be(1500.50m);
        response.Status.Should().Be(EsewaPaymentStatus.Complete);
        response.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void TotalAmount_WithJsonString_ParsesCorrectly()
    {
        string json = """{"total_amount": "250.75", "status": "PENDING"}""";
        var response = JsonSerializer.Deserialize<EPayStatusResponse>(json, _jsonOptions);

        response.Should().NotBeNull();
        response!.TotalAmount.Should().Be(250.75m);
        response.Status.Should().Be(EsewaPaymentStatus.Pending);
        response.IsPending.Should().BeTrue();
    }

    [Fact]
    public void TotalAmount_WithCommaFormattedString_ParsesCorrectly()
    {
        string json = """{"total_amount": "10,500.25", "status": "CANCELED"}""";
        var response = JsonSerializer.Deserialize<EPayStatusResponse>(json, _jsonOptions);

        response.Should().NotBeNull();
        response!.TotalAmount.Should().Be(10500.25m);
        response.Status.Should().Be(EsewaPaymentStatus.Canceled);
        response.IsCanceled.Should().BeTrue();
    }

    [Fact]
    public void EffectiveRefId_ResolvesRefIdWhenAvailable()
    {
        string json = """{"ref_id": "REF-001", "transaction_code": "CODE-002"}""";
        var response = JsonSerializer.Deserialize<EPayStatusResponse>(json, _jsonOptions);

        response.Should().NotBeNull();
        response!.RefId.Should().Be("REF-001");
        response.TransactionCode.Should().Be("CODE-002");
        response.EffectiveRefId.Should().Be("REF-001");
    }

    [Fact]
    public void EffectiveRefId_ResolvesTransactionCodeWhenRefIdIsNull()
    {
        string json = """{"ref_id": null, "transaction_code": "CODE-002"}""";
        var response = JsonSerializer.Deserialize<EPayStatusResponse>(json, _jsonOptions);

        response.Should().NotBeNull();
        response!.EffectiveRefId.Should().Be("CODE-002");
    }

    [Fact]
    public void ErrorMessage_DeserializesCorrectly()
    {
        string json = """{"error_message": "Service unavailable", "status": "NOT_FOUND"}""";
        var response = JsonSerializer.Deserialize<EPayStatusResponse>(json, _jsonOptions);

        response.Should().NotBeNull();
        response!.ErrorMessage.Should().Be("Service unavailable");
        response.Status.Should().Be(EsewaPaymentStatus.NotFound);
    }
}

