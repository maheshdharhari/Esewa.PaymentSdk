using System.Security.Cryptography;
using System.Text;
using Esewa.PaymentSdk.Core;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class HmacSha256SignatureServiceTests
{
    private readonly HmacSha256SignatureService _service = new();

    [Fact]
    public void GenerateSignature_WithKnownInputs_ProducesCorrectHmacSha256Base64()
    {
        // Arrange
        const string message = "total_amount=100,transaction_uuid=11-201-13,product_code=EPAYTEST";
        const string secretKey = "8gBm/:&EnhH.1/q";

        // Compute reference expected value
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        string expectedBase64 = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(message)));

        // Act
        string actualSignature = _service.GenerateSignature(message, secretKey);

        // Assert
        actualSignature.Should().NotBeNullOrEmpty();
        actualSignature.Should().Be(expectedBase64);
    }

    [Fact]
    public void GenerateEPaySignature_ConstructsExactCanonicalMessage()
    {
        // Arrange
        const string totalAmount = "150.5";
        const string uuid = "ORDER-999";
        const string productCode = "EPAYTEST";
        const string secretKey = "8gBm/:&EnhH.1/q";

        string expectedCanonical = $"total_amount={totalAmount},transaction_uuid={uuid},product_code={productCode}";
        string expectedSignature = _service.GenerateSignature(expectedCanonical, secretKey);

        // Act
        string generated = _service.GenerateEPaySignature(totalAmount, uuid, productCode, secretKey);

        // Assert
        generated.Should().Be(expectedSignature);
    }

    [Fact]
    public void VerifySignature_WithValidSignature_ReturnsTrue()
    {
        // Arrange
        const string message = "total_amount=250,transaction_uuid=TX-1234,product_code=EPAYTEST";
        const string secretKey = "secret-key-123";
        string signature = _service.GenerateSignature(message, secretKey);

        // Act
        bool isValid = _service.VerifySignature(message, signature, secretKey);

        // Assert
        isValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("total_amount=251,transaction_uuid=TX-1234,product_code=EPAYTEST")] // Tampered amount
    [InlineData("total_amount=250,transaction_uuid=TX-9999,product_code=EPAYTEST")] // Tampered UUID
    [InlineData("total_amount=250,transaction_uuid=TX-1234,product_code=OTHERCODE")] // Tampered product code
    public void VerifySignature_WithTamperedMessage_ReturnsFalse(string tamperedMessage)
    {
        // Arrange
        const string originalMessage = "total_amount=250,transaction_uuid=TX-1234,product_code=EPAYTEST";
        const string secretKey = "secret-key-123";
        string originalSignature = _service.GenerateSignature(originalMessage, secretKey);

        // Act
        bool isValid = _service.VerifySignature(tamperedMessage, originalSignature, secretKey);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void VerifySignature_WithWrongSecretKey_ReturnsFalse()
    {
        // Arrange
        const string message = "total_amount=100,transaction_uuid=TX-1,product_code=EPAYTEST";
        string signature = _service.GenerateSignature(message, "correct-secret");

        // Act
        bool isValid = _service.VerifySignature(message, signature, "wrong-secret");

        // Assert
        isValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("not-a-valid-base64!@#")]
    [InlineData("AAAA")] // Valid base64, incorrect hash length
    public void VerifySignature_WithInvalidOrMalformedSignature_ReturnsFalseSafelyWithoutThrowing(string badSignature)
    {
        // Act
        bool result = _service.VerifySignature("any-message", badSignature, "secret");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyCallbackSignature_ReconstructsCanonicalMessageAccordingToSignedFieldNames()
    {
        // Arrange
        const string secretKey = "8gBm/:&EnhH.1/q";
        var fields = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE",
            ["total_amount"] = "1,000.0",
            ["transaction_uuid"] = "ORD-123",
            ["product_code"] = "EPAYTEST",
            ["signed_field_names"] = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names"
        };

        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";
        string canonical = "transaction_code=000741X,status=COMPLETE,total_amount=1,000.0,transaction_uuid=ORD-123,product_code=EPAYTEST,signed_field_names=" + signedFieldNames;
        string validSignature = _service.GenerateSignature(canonical, secretKey);

        // Act
        bool result = _service.VerifyCallbackSignature(fields, signedFieldNames, validSignature, secretKey);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyCallbackSignature_WithMissingField_ReturnsFalse()
    {
        // Arrange
        const string secretKey = "8gBm/:&EnhH.1/q";
        var fields = new Dictionary<string, string>
        {
            ["transaction_code"] = "000741X",
            ["status"] = "COMPLETE"
            // Missing total_amount, transaction_uuid, etc.
        };

        const string signedFieldNames = "transaction_code,status,total_amount,transaction_uuid,product_code,signed_field_names";

        // Act
        bool result = _service.VerifyCallbackSignature(fields, signedFieldNames, "some-sig", secretKey);

        // Assert
        result.Should().BeFalse();
    }
}
