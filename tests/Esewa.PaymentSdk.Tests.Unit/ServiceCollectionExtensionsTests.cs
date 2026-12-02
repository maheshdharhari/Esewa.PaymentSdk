using Esewa.PaymentSdk.AspNetCore;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.Intent;
using Esewa.PaymentSdk.Token;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEsewaPaymentSdk_WithAction_RegistersAllServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEsewaPaymentSdk(opt =>
        {
            opt.ProductCode = "CUSTOM_MERCHANT";
            opt.SecretKey = "custom_secret_key";
            opt.Environment = EsewaEnvironment.Production;
        });

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<EsewaOptions>>().Value;
        options.ProductCode.Should().Be("CUSTOM_MERCHANT");
        options.SecretKey.Should().Be("custom_secret_key");
        options.Environment.Should().Be(EsewaEnvironment.Production);

        provider.GetRequiredService<IEsewaSignatureService>().Should().BeOfType<HmacSha256SignatureService>();
        provider.GetRequiredService<IIdempotencyStore>().Should().BeOfType<InMemoryIdempotencyStore>();
        provider.GetRequiredService<IEPayClient>().Should().BeOfType<EPayClient>();
        provider.GetRequiredService<IEsewaIntentService>().Should().BeOfType<EsewaIntentService>();
        provider.GetRequiredService<ITokenPaymentClient>().Should().BeOfType<TokenPaymentClient>();
    }

    [Fact]
    public void AddEsewaPaymentSdk_WithConfiguration_BindsValuesCorrectly()
    {
        var configData = new Dictionary<string, string?>
        {
            ["Esewa:ProductCode"] = "CONFIG_MERCHANT",
            ["Esewa:SecretKey"] = "config_secret_123",
            ["Esewa:Environment"] = "Sandbox",
            ["Esewa:TimeoutSeconds"] = "45",
            ["Esewa:MaxRetryCount"] = "2"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEsewaPaymentSdk(configuration);

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<EsewaOptions>>().Value;
        options.ProductCode.Should().Be("CONFIG_MERCHANT");
        options.SecretKey.Should().Be("config_secret_123");
        options.TimeoutSeconds.Should().Be(45);
        options.MaxRetryCount.Should().Be(2);
    }
}

