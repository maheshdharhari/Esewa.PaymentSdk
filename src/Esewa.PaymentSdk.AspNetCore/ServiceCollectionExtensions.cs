using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.Intent;
using Esewa.PaymentSdk.Token;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Esewa.PaymentSdk.AspNetCore;

/// <summary>
/// Extension methods for registering official eSewa Payment SDK services in the ASP.NET Core dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers eSewa Payment SDK services using programmatic configuration.
    /// </summary>
    public static IServiceCollection AddEsewaPaymentSdk(
        this IServiceCollection services,
        Action<EsewaOptions>? configureOptions = null)
    {
        var optionsBuilder = services.AddOptions<EsewaOptions>();
        if (configureOptions != null)
        {
            optionsBuilder.Configure(configureOptions);
        }

        optionsBuilder.ValidateDataAnnotations();

        return RegisterCommonServices(services);
    }

    /// <summary>
    /// Registers eSewa Payment SDK services binding configuration from an <see cref="IConfiguration"/> section.
    /// </summary>
    public static IServiceCollection AddEsewaPaymentSdk(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = EsewaOptions.ConfigurationSectionName)
    {
        services.AddOptions<EsewaOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations();

        return RegisterCommonServices(services);
    }

    private static IServiceCollection RegisterCommonServices(IServiceCollection services)
    {
        // Core Cryptography & Idempotency
        services.TryAddSingleton<IEsewaSignatureService, HmacSha256SignatureService>();
        services.TryAddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();

        // Logging Handler
        services.TryAddTransient<EsewaLoggingDelegatingHandler>();

        // Named HttpClient for ePay
        services.AddHttpClient<IEPayClient, EPayClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<EsewaOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        })
        .AddHttpMessageHandler<EsewaLoggingDelegatingHandler>();

        // Mobile Intent Service
        services.TryAddScoped<IEsewaIntentService, EsewaIntentService>();

        // Named HttpClient for Token
        services.AddHttpClient<ITokenPaymentClient, TokenPaymentClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<EsewaOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        })
        .AddHttpMessageHandler<EsewaLoggingDelegatingHandler>();

        return services;
    }
}
