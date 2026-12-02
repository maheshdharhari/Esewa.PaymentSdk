using System.Text;
using System.Text.Json;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay.Models;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EPayCallbackResultTests
{
    private readonly HmacSha256SignatureService _signatureService = new();
    private const string SecretKey = "8gBm/:&EnhH.1/q";

    [Fact]
    public void FromBase64_WithUrlEncodedBase64Data_DecodesSuccessfully()
    {
        // Arrange
        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";
        const string canonical = "transaction_code=000741X,status=COMPLETE,total_amount=500,transaction_uuid=ORD-URL,product_code=EPAYTEST,signed_field_names=" + signedFieldNames;
        string signature = _signatureService.GenerateSignature(canonical, SecretKey);

        var payloadObj = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE",
            ["total_amount"] = "500",
            ["transaction_uuid"] = "ORD-URL",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = signedFieldNames,
            ["signature"] = signature
        };

        string json = JsonSerializer.Serialize(payloadObj);
        string rawB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        string urlEncodedB64 = System.Net.WebUtility.UrlEncode(rawB64);

        // Act
        var result = EPayCallbackResult.FromBase64(urlEncodedB64, SecretKey, _signatureService);

        // Assert
        result.Should().NotBeNull();
        result.TransactionUuid.Should().Be("ORD-URL");
        result.IsSignatureValid.Should().BeTrue();
    }

    [Fact]
    public void FromBase64_WithValidPayload_DecodesAndVerifiesSignatureSuccessfully()
    {
        // Arrange
        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";
        const string canonical = "transaction_code=000741X,status=COMPLETE,total_amount=1,000.0,transaction_uuid=ORD-123,product_code=EPAYTEST,signed_field_names=" + signedFieldNames;
        string signature = _signatureService.GenerateSignature(canonical, SecretKey);

        var payloadObj = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE",
            ["total_amount"] = "1,000.0",
            ["transaction_uuid"] = "ORD-123",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = signedFieldNames,
            ["signature"] = signature
        };

        string json = JsonSerializer.Serialize(payloadObj);
        string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));

        // Act
        var result = EPayCallbackResult.FromBase64(base64Data, SecretKey, _signatureService);

        // Assert
        result.Should().NotBeNull();
        result.TransactionCode.Should().Be("000741X");
        result.Status.Should().Be(EsewaPaymentStatus.Complete);
        result.TotalAmount.Should().Be(1000.0m);
        result.RawTotalAmount.Should().Be("1,000.0");
        result.TransactionUuid.Should().Be("ORD-123");
        result.ProductCode.Should().Be("EPAYTEST");
        result.IsSignatureValid.Should().BeTrue();
    }

    [Fact]
    public void FromBase64_WithTamperedAmount_DetectsSignatureTampering()
    {
        // Arrange
        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";
        // Signature calculated for 500
        string signature = _signatureService.GenerateSignature("transaction_code=000741X,status=COMPLETE,total_amount=500,transaction_uuid=ORD-123,product_code=EPAYTEST,signed_field_names=" + signedFieldNames, SecretKey);

        // But payload has amount 5000 (tampered by malicious user)
        var payloadObj = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE",
            ["total_amount"] = "5000",
            ["transaction_uuid"] = "ORD-123",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = signedFieldNames,
            ["signature"] = signature
        };

        string json = JsonSerializer.Serialize(payloadObj);
        string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));

        // Act
        var result = EPayCallbackResult.FromBase64(base64Data, SecretKey, _signatureService);

        // Assert
        result.IsSignatureValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("COMPLETE", EsewaPaymentStatus.Complete)]
    [InlineData("PENDING", EsewaPaymentStatus.Pending)]
    [InlineData("CANCELED", EsewaPaymentStatus.Canceled)]
    [InlineData("CANCELLED", EsewaPaymentStatus.Canceled)]
    [InlineData("NOT_FOUND", EsewaPaymentStatus.NotFound)]
    [InlineData("AMBIGUOUS", EsewaPaymentStatus.Ambiguous)]
    [InlineData("FULL_REFUND", EsewaPaymentStatus.FullRefund)]
    [InlineData("PARTIAL_REFUND", EsewaPaymentStatus.PartialRefund)]
    public void FromBase64_ParsesAllDocumentedStatuses(string rawStatus, EsewaPaymentStatus expected)
    {
        var payloadObj = new Dictionary<string, string>
        {
            ["status"] = rawStatus,
            ["transaction_uuid"] = "ORD-STATUS-TEST"
        };

        string json = JsonSerializer.Serialize(payloadObj);
        string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));

        var result = EPayCallbackResult.FromBase64(base64Data, SecretKey, _signatureService);

        result.Status.Should().Be(expected);
    }

    [Fact]
    public void FromBase64_WithInvalidBase64_ThrowsValidationException()
    {
        var act = () => EPayCallbackResult.FromBase64("This is not base64 at all!", SecretKey, _signatureService);
        act.Should().Throw<EsewaValidationException>();
    }
}
