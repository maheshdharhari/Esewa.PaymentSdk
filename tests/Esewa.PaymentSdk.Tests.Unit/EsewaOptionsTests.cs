using System.ComponentModel.DataAnnotations;
using Esewa.PaymentSdk.Core;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EsewaOptionsTests
{
    [Fact]
    public void DefaultOptions_AreConfiguredForSandbox()
    {
        var options = new EsewaOptions();

        options.Environment.Should().Be(EsewaEnvironment.Sandbox);
        options.ProductCode.Should().Be("EPAYTEST");
        options.SecretKey.Should().Be("8gBm/:&EnhH.1/q");
        options.TimeoutSeconds.Should().Be(30);
        options.MaxRetryCount.Should().Be(3);
        options.SuccessUrl.Should().BeNull();
        options.FailureUrl.Should().BeNull();
        options.TokenMerchantId.Should().BeNull();
        options.TokenMerchantPassword.Should().BeNull();
    }

    [Fact]
    public void Validate_WithValidOptions_DoesNotThrow()
    {
        var options = new EsewaOptions
        {
            ProductCode = "EPAYTEST",
            SecretKey = "secret-123"
        };

        var act = () => options.Validate();
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_WithEmptyProductCode_ThrowsValidationException(string? emptyProductCode)
    {
        var options = new EsewaOptions
        {
            ProductCode = emptyProductCode!,
            SecretKey = "secret-123"
        };

        var act = () => options.Validate();
        act.Should().Throw<EsewaValidationException>()
           .WithMessage("*ProductCode cannot be empty*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_WithEmptySecretKey_ThrowsValidationException(string? emptySecretKey)
    {
        var options = new EsewaOptions
        {
            ProductCode = "EPAYTEST",
            SecretKey = emptySecretKey!
        };

        var act = () => options.Validate();
        act.Should().Throw<EsewaValidationException>()
           .WithMessage("*SecretKey cannot be empty*");
    }

    [Theory]
    [InlineData(4)]   // Below minimum 5
    [InlineData(301)] // Above maximum 300
    public void DataAnnotations_TimeoutSecondsOutsideRange_FailsValidation(int invalidTimeout)
    {
        var options = new EsewaOptions
        {
            ProductCode = "EPAYTEST",
            SecretKey = "secret-123",
            TimeoutSeconds = invalidTimeout
        };

        var context = new ValidationContext(options);
        var results = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(options, context, results, true);

        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains("TimeoutSeconds"));
    }

    [Theory]
    [InlineData(-1)] // Below minimum 0
    [InlineData(6)]  // Above maximum 5
    public void DataAnnotations_MaxRetryCountOutsideRange_FailsValidation(int invalidRetryCount)
    {
        var options = new EsewaOptions
        {
            ProductCode = "EPAYTEST",
            SecretKey = "secret-123",
            MaxRetryCount = invalidRetryCount
        };

        var context = new ValidationContext(options);
        var results = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(options, context, results, true);

        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains("MaxRetryCount"));
    }
}
