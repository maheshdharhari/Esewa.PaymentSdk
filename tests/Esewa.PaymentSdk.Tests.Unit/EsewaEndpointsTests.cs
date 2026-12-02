using Esewa.PaymentSdk.Core;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EsewaEndpointsTests
{
    [Theory]
    [InlineData(EsewaEnvironment.Sandbox, EsewaEndpoints.SandboxEPayCheckoutFormUrl)]
    [InlineData(EsewaEnvironment.Production, EsewaEndpoints.ProductionEPayCheckoutFormUrl)]
    public void GetEPayCheckoutFormUrl_ReturnsExpectedEndpoint(EsewaEnvironment env, string expectedUrl)
    {
        string actual = EsewaEndpoints.GetEPayCheckoutFormUrl(env);
        actual.Should().Be(expectedUrl);
    }

    [Fact]
    public void GetEPayCheckoutFormUrl_WithUatAlias_ReturnsSandboxEndpoint()
    {
        string actual = EsewaEndpoints.GetEPayCheckoutFormUrl(EsewaEnvironment.Uat);
        actual.Should().Be(EsewaEndpoints.SandboxEPayCheckoutFormUrl);
    }

    [Theory]
    [InlineData(EsewaEnvironment.Sandbox, EsewaEndpoints.SandboxEPayStatusCheckUrl)]
    [InlineData(EsewaEnvironment.Production, EsewaEndpoints.ProductionEPayStatusCheckUrl)]
    public void GetEPayStatusCheckUrl_ReturnsExpectedEndpoint(EsewaEnvironment env, string expectedUrl)
    {
        string actual = EsewaEndpoints.GetEPayStatusCheckUrl(env);
        actual.Should().Be(expectedUrl);
    }

    [Fact]
    public void GetEPayStatusCheckUrl_WithUatAlias_ReturnsSandboxEndpoint()
    {
        string actual = EsewaEndpoints.GetEPayStatusCheckUrl(EsewaEnvironment.Uat);
        actual.Should().Be(EsewaEndpoints.SandboxEPayStatusCheckUrl);
    }

    [Fact]
    public void GetTokenInquiryUrl_EscapesRequestIdProperly()
    {
        string sandboxInquiry = EsewaEndpoints.GetTokenInquiryUrl(EsewaEnvironment.Sandbox, "REQ 123/ABC");
        sandboxInquiry.Should().Be("https://rc.esewa.com.np/mobile/token/api/inquiry/REQ%20123%2FABC");

        string prodInquiry = EsewaEndpoints.GetTokenInquiryUrl(EsewaEnvironment.Production, "REQ-456");
        prodInquiry.Should().Be("https://esewa.com.np/mobile/token/api/inquiry/REQ-456");
    }

    [Theory]
    [InlineData(EsewaEnvironment.Sandbox, EsewaEndpoints.SandboxTokenPaymentUrl)]
    [InlineData(EsewaEnvironment.Production, EsewaEndpoints.ProductionTokenPaymentUrl)]
    public void GetTokenPaymentUrl_ReturnsExpectedEndpoint(EsewaEnvironment env, string expectedUrl)
    {
        string actual = EsewaEndpoints.GetTokenPaymentUrl(env);
        actual.Should().Be(expectedUrl);
    }
}
