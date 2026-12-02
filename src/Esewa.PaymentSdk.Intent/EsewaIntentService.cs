using System.Text;
using Esewa.PaymentSdk.EPay;
using Esewa.PaymentSdk.EPay.Models;
using Microsoft.Extensions.Logging;

namespace Esewa.PaymentSdk.Intent;

/// <summary>
/// Service implementation for generating mobile app deep links and web checkout fallbacks.
/// </summary>
public class EsewaIntentService : IEsewaIntentService
{
    private readonly IEPayClient _epayClient;
    private readonly ILogger<EsewaIntentService> _logger;

    public const string EsewaAppPackageName = "com.f1soft.esewa";

    public EsewaIntentService(IEPayClient epayClient, ILogger<EsewaIntentService> logger)
    {
        _epayClient = epayClient ?? throw new ArgumentNullException(nameof(epayClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public EsewaIntentResult CreateIntentPayment(EPayPaymentRequest request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        var webSubmission = _epayClient.PreparePaymentForm(request);

        var queryStringBuilder = new StringBuilder();
        bool first = true;
        foreach (var (key, value) in webSubmission.Fields)
        {
            if (!first)
            {
                queryStringBuilder.Append('&');
            }
            first = false;
            queryStringBuilder.Append(Uri.EscapeDataString(key))
                              .Append('=')
                              .Append(Uri.EscapeDataString(value));
        }

        string queryString = queryStringBuilder.ToString();

        // 1. Standard custom scheme deep link (iOS / general deep link)
        string deepLinkUrl = $"esewa://epay/main?{queryString}";

        // 2. Android Intent URI syntax
        string androidIntentUrl = $"intent://epay/main?{queryString}#Intent;scheme=esewa;package={EsewaAppPackageName};end";

        _logger.LogInformation("Generated mobile intent URLs for TransactionUuid: {TransactionUuid}", request.TransactionUuid);

        return new EsewaIntentResult
        {
            DeepLinkUrl = deepLinkUrl,
            AndroidIntentUrl = androidIntentUrl,
            WebFallbackSubmission = webSubmission,
            TransactionUuid = request.TransactionUuid
        };
    }
}
