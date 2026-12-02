using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Esewa.PaymentSdk.Core;

/// <summary>
/// HTTP delegating handler that safely logs outbound eSewa HTTP calls with sensitive fields redacted.
/// </summary>
public class EsewaLoggingDelegatingHandler : DelegatingHandler
{
    private readonly ILogger<EsewaLoggingDelegatingHandler> _logger;

    public EsewaLoggingDelegatingHandler(ILogger<EsewaLoggingDelegatingHandler> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var sanitizedUri = EsewaSanitizer.SanitizeUri(request.RequestUri);
        var stopwatch = Stopwatch.StartNew();

        _logger.LogDebug("Sending HTTP {Method} to eSewa: {Uri}", request.Method, sanitizedUri);

        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "HTTP {Method} to eSewa failed after {ElapsedMs}ms: {Uri}", request.Method, stopwatch.ElapsedMilliseconds, sanitizedUri);
            throw;
        }

        stopwatch.Stop();
        _logger.LogDebug("Received HTTP {StatusCode} from eSewa in {ElapsedMs}ms: {Uri}", response.StatusCode, stopwatch.ElapsedMilliseconds, sanitizedUri);

        return response;
    }
}
