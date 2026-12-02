using Esewa.PaymentSdk.Core;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class CoreAndSanitizerTests
{
    [Fact]
    public async Task InMemoryIdempotencyStore_RecordsAndDetectsProcessedTransactions()
    {
        var store = new InMemoryIdempotencyStore();
        const string uuid = "ORD-ABC-123";

        // Initial check
        bool initialExists = await store.HasBeenProcessedAsync(uuid);
        initialExists.Should().BeFalse();

        // Mark as processed
        await store.MarkAsProcessedAsync(uuid, "000741X");

        // Subsequent check
        bool subsequentExists = await store.HasBeenProcessedAsync(uuid);
        subsequentExists.Should().BeTrue();
    }

    [Fact]
    public void EsewaSanitizer_SanitizesSensitiveJsonKeys()
    {
        string rawJson = "{\"productCode\":\"EPAYTEST\",\"secretKey\":\"secret-12345\",\"password\":\"mypassword\",\"otp\":\"123456\"}";
        string sanitized = EsewaSanitizer.SanitizeJson(rawJson);

        sanitized.Should().NotContain("secret-12345");
        sanitized.Should().NotContain("mypassword");
        sanitized.Should().NotContain("123456");
        sanitized.Should().Contain("\"secretKey\":\"[REDACTED]\"");
        sanitized.Should().Contain("\"password\":\"[REDACTED]\"");
        sanitized.Should().Contain("\"otp\":\"[REDACTED]\"");
    }

    [Fact]
    public void EsewaSanitizer_SanitizesQueryParams()
    {
        var uri = new Uri("https://example.com/api?secret_key=topsecret&product_code=EPAYTEST&otp=654321");
        string sanitized = EsewaSanitizer.SanitizeUri(uri);

        sanitized.Should().NotContain("topsecret");
        sanitized.Should().NotContain("654321");
        sanitized.Should().Contain("secret_key=[REDACTED]");
        sanitized.Should().Contain("otp=[REDACTED]");
    }
}
