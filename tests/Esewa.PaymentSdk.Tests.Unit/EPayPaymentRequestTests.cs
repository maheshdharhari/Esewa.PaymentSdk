using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay.Models;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EPayPaymentRequestTests
{
    private readonly HmacSha256SignatureService _signatureService = new();

    [Fact]
    public void Validate_WithMoreThanTwoDecimalPlaces_ThrowsValidationException()
    {
        var request = new EPayPaymentRequest
        {
            Amount = 100.555m,
            TransactionUuid = "TX-01"
        };

        var act = () => request.Validate();
        act.Should().Throw<EsewaValidationException>()
           .WithMessage("*more than 2 decimal places*");
    }

    [Theory]
    [InlineData("/relative/path")]
    [InlineData("not-a-valid-url")]
    public void BuildFormFields_WithNonAbsoluteUrls_ThrowsValidationException(string nonAbsoluteUrl)
    {
        var request = new EPayPaymentRequest
        {
            Amount = 100m,
            TransactionUuid = "TX-01"
        };

        var act = () => request.BuildFormFields("secret", _signatureService, "EPAYTEST", nonAbsoluteUrl, "https://example.com/fail");
        act.Should().Throw<EsewaValidationException>()
           .WithMessage("*absolute URL*");
    }

    [Fact]
    public void TotalAmount_ComputesSumOfAmountAndAllChargesCorrectly()
    {
        // Arrange
        var request = new EPayPaymentRequest
        {
            Amount = 100m,
            TaxAmount = 13m,
            ProductServiceCharge = 5m,
            ProductDeliveryCharge = 10m,
            TransactionUuid = "TX-01"
        };

        // Assert
        request.TotalAmount.Should().Be(128m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Validate_WithInvalidAmount_ThrowsValidationException(decimal invalidAmount)
    {
        var request = new EPayPaymentRequest
        {
            Amount = invalidAmount,
            TransactionUuid = "TX-01"
        };

        var act = () => request.Validate();
        act.Should().Throw<EsewaValidationException>()
           .WithMessage("*Amount must be greater than zero*");
    }

    [Fact]
    public void Validate_WithNegativeCharges_ThrowsValidationException()
    {
        var request = new EPayPaymentRequest
        {
            Amount = 100m,
            TaxAmount = -5m,
            TransactionUuid = "TX-01"
        };

        var act = () => request.Validate();
        act.Should().Throw<EsewaValidationException>();
    }

    [Fact]
    public void Validate_WithEmptyTransactionUuid_ThrowsValidationException()
    {
        var request = new EPayPaymentRequest
        {
            Amount = 100m,
            TransactionUuid = ""
        };

        var act = () => request.Validate();
        act.Should().Throw<EsewaValidationException>()
           .WithMessage("*TransactionUuid*");
    }

    [Fact]
    public void BuildFormFields_ConstructsAllElevenMandatoryFieldsWithInvariantNumbers()
    {
        // Arrange
        var request = new EPayPaymentRequest
        {
            Amount = 100.50m,
            TaxAmount = 13.06m,
            ProductServiceCharge = 2.00m,
            ProductDeliveryCharge = 0m,
            TransactionUuid = "ORDER-5544"
        };

        const string secretKey = "8gBm/:&EnhH.1/q";
        const string productCode = "EPAYTEST";
        const string successUrl = "https://merchant.example.com/payment/success";
        const string failureUrl = "https://merchant.example.com/payment/failure";

        // Act
        var fields = request.BuildFormFields(secretKey, _signatureService, productCode, successUrl, failureUrl);

        // Assert
        fields.Should().HaveCount(11);
        fields["amount"].Should().Be("100.5");
        fields["tax_amount"].Should().Be("13.06");
        fields["product_service_charge"].Should().Be("2");
        fields["product_delivery_charge"].Should().Be("0");
        fields["total_amount"].Should().Be("115.56");
        fields["transaction_uuid"].Should().Be("ORDER-5544");
        fields["product_code"].Should().Be(productCode);
        fields["success_url"].Should().Be(successUrl);
        fields["failure_url"].Should().Be(failureUrl);
        fields["signed_field_names"].Should().Be("total_amount,transaction_uuid,product_code");
        fields.Should().ContainKey("signature");

        // Verify the signature in fields
        bool validSig = _signatureService.VerifySignature(
            "total_amount=115.56,transaction_uuid=ORDER-5544,product_code=EPAYTEST",
            fields["signature"],
            secretKey);
        validSig.Should().BeTrue();
    }
}
