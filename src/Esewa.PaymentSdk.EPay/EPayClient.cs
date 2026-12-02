using System.Globalization;
using System.Net;
using System.Text.Json;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.EPay.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Esewa.PaymentSdk.EPay;

/// <summary>
/// Production-ready client for official eSewa ePay v2 integration.
/// </summary>
public class EPayClient : IEPayClient
{
    private readonly HttpClient _httpClient;
    private readonly EsewaOptions _options;
    private readonly IEsewaSignatureService _signatureService;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly ILogger<EPayClient> _logger;

    public EPayClient(
        HttpClient httpClient,
        IOptions<EsewaOptions> options,
        IEsewaSignatureService signatureService,
        IIdempotencyStore idempotencyStore,
        ILogger<EPayClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _signatureService = signatureService ?? throw new ArgumentNullException(nameof(signatureService));
        _idempotencyStore = idempotencyStore ?? throw new ArgumentNullException(nameof(idempotencyStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _options.Validate();
    }

    /// <inheritdoc />
    public EPayFormSubmission PreparePaymentForm(EPayPaymentRequest request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        string effectiveProductCode = !string.IsNullOrWhiteSpace(request.ProductCode)
            ? request.ProductCode
            : _options.ProductCode;

        string effectiveSuccessUrl = !string.IsNullOrWhiteSpace(request.SuccessUrl)
            ? request.SuccessUrl
            : _options.SuccessUrl ?? throw new EsewaValidationException("SuccessUrl must be configured in request or options.");

        string effectiveFailureUrl = !string.IsNullOrWhiteSpace(request.FailureUrl)
            ? request.FailureUrl
            : _options.FailureUrl ?? throw new EsewaValidationException("FailureUrl must be configured in request or options.");

        var fields = request.BuildFormFields(
            _options.SecretKey,
            _signatureService,
            effectiveProductCode,
            effectiveSuccessUrl,
            effectiveFailureUrl);

        string checkoutUrl = EsewaEndpoints.GetEPayCheckoutFormUrl(_options.Environment);
        _logger.LogInformation("Prepared ePay checkout form for TransactionUuid {TransactionUuid}, TotalAmount {TotalAmount}",
            request.TransactionUuid, request.TotalAmount);

        return new EPayFormSubmission(checkoutUrl, fields);
    }

    /// <inheritdoc />
    public string GenerateAutoSubmitHtml(EPayPaymentRequest request)
    {
        var submission = PreparePaymentForm(request);
        return submission.ToHtmlDocument();
    }

    /// <inheritdoc />
    public EPayCallbackResult ProcessCallback(string base64Data)
    {
        _logger.LogDebug("Processing incoming ePay callback data.");
        var result = EPayCallbackResult.FromBase64(base64Data, _options.SecretKey, _signatureService);

        if (!result.IsSignatureValid)
        {
            _logger.LogWarning("Callback signature verification FAILED for TransactionUuid {TransactionUuid}", result.TransactionUuid);
        }
        else
        {
            _logger.LogInformation("Callback signature verification SUCCEEDED for TransactionUuid {TransactionUuid}, Status {Status}",
                result.TransactionUuid, result.Status);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<EPayStatusResponse> CheckStatusAsync(
        string transactionUuid,
        decimal totalAmount,
        string? productCode = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(transactionUuid))
            throw new EsewaValidationException("transactionUuid cannot be empty.");
        if (totalAmount <= 0)
            throw new EsewaValidationException("totalAmount must be greater than zero.");

        string effectiveProductCode = !string.IsNullOrWhiteSpace(productCode)
            ? productCode
            : _options.ProductCode;

        string totalAmountStr = totalAmount.ToString("0.##", CultureInfo.InvariantCulture);
        string statusCheckBaseUrl = EsewaEndpoints.GetEPayStatusCheckUrl(_options.Environment);

        var uriBuilder = new UriBuilder(statusCheckBaseUrl)
        {
            Query = $"product_code={Uri.EscapeDataString(effectiveProductCode)}&total_amount={Uri.EscapeDataString(totalAmountStr)}&transaction_uuid={Uri.EscapeDataString(transactionUuid)}"
        };
        string requestUrl = uriBuilder.Uri.ToString();

        _logger.LogInformation("Querying eSewa transaction status for UUID: {TransactionUuid}, Amount: {TotalAmount}",
            transactionUuid, totalAmountStr);

        int maxRetries = Math.Max(0, _options.MaxRetryCount);
        int attempt = 0;
        Exception? lastException = null;

        while (attempt <= maxRetries)
        {
            attempt++;
            try
            {
                using var requestMessage = new HttpRequestMessage(HttpMethod.Get, requestUrl);
                using var responseMessage = await _httpClient.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);

                string responseBody = await responseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

                if (!responseMessage.IsSuccessStatusCode)
                {
                    _logger.LogWarning("eSewa status check returned HTTP {StatusCode}. Body: {Body}",
                        responseMessage.StatusCode, responseBody);

                    if ((int)responseMessage.StatusCode >= 500 && attempt <= maxRetries)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cancellationToken).ConfigureAwait(false);
                        continue;
                    }

                    throw new EsewaApiException(
                        $"eSewa status check failed with HTTP {responseMessage.StatusCode}",
                        responseMessage.StatusCode,
                        responseBody);
                }

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var statusResponse = JsonSerializer.Deserialize<EPayStatusResponse>(responseBody, options);

                if (statusResponse == null)
                {
                    throw new EsewaApiException("eSewa status check response could not be deserialized.", responseMessage.StatusCode, responseBody);
                }

                statusResponse.RawJson = responseBody;
                _logger.LogInformation("eSewa status check result for UUID {TransactionUuid}: Status={Status}, RefId={RefId}",
                    transactionUuid, statusResponse.Status, statusResponse.RefId);

                return statusResponse;
            }
            catch (HttpRequestException ex) when (attempt <= maxRetries)
            {
                lastException = ex;
                _logger.LogWarning("Transient HTTP error querying eSewa status (attempt {Attempt}/{MaxRetries}): {Message}",
                    attempt, maxRetries, ex.Message);
                await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested && attempt <= maxRetries)
            {
                lastException = ex;
                _logger.LogWarning("Timeout querying eSewa status (attempt {Attempt}/{MaxRetries})", attempt, maxRetries);
                await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cancellationToken).ConfigureAwait(false);
            }
        }

        if (lastException != null)
        {
            throw new EsewaApiException($"Failed to query eSewa transaction status after {attempt} attempts: {lastException.Message}", lastException);
        }

        throw new EsewaApiException($"Failed to query eSewa transaction status after {attempt} attempts.");
    }

    /// <inheritdoc />
    public async Task<EPayVerificationResult> VerifyAndFinalizeAsync(string base64CallbackData, CancellationToken cancellationToken = default)
    {
        var callback = ProcessCallback(base64CallbackData);

        var result = new EPayVerificationResult
        {
            CallbackResult = callback,
            TransactionUuid = callback.TransactionUuid,
            TransactionCode = callback.TransactionCode
        };

        if (!callback.IsSignatureValid)
        {
            result.IsSuccess = false;
            result.ErrorMessage = "HMAC-SHA256 signature verification failed. The callback payload may have been tampered with.";
            return result;
        }

        if (string.IsNullOrWhiteSpace(callback.TransactionUuid))
        {
            result.IsSuccess = false;
            result.ErrorMessage = "Callback payload did not contain a valid transaction_uuid.";
            return result;
        }

        // Idempotency check: has this transaction already been completed and processed?
        bool alreadyProcessed = await _idempotencyStore.HasBeenProcessedAsync(callback.TransactionUuid, cancellationToken).ConfigureAwait(false);
        if (alreadyProcessed)
        {
            _logger.LogInformation("Transaction UUID {TransactionUuid} has already been processed (idempotent duplicate).", callback.TransactionUuid);
            result.IsDuplicate = true;
            result.IsSuccess = true;
            return result;
        }

        // Authoritative server-to-server check
        try
        {
            var statusResponse = await CheckStatusAsync(
                callback.TransactionUuid,
                callback.TotalAmount,
                callback.ProductCode,
                cancellationToken).ConfigureAwait(false);

            result.StatusResponse = statusResponse;

            if (statusResponse.IsSuccess)
            {
                // Commit to idempotency store
                string refId = statusResponse.EffectiveRefId ?? callback.TransactionCode ?? "VERIFIED";
                await _idempotencyStore.MarkAsProcessedAsync(callback.TransactionUuid, refId, cancellationToken).ConfigureAwait(false);

                result.IsSuccess = true;
                result.TransactionCode = refId;
                _logger.LogInformation("Transaction UUID {TransactionUuid} verified and marked as processed successfully.", callback.TransactionUuid);
            }
            else
            {
                result.IsSuccess = false;
                result.ErrorMessage = !string.IsNullOrWhiteSpace(statusResponse.ErrorMessage)
                    ? statusResponse.ErrorMessage
                    : $"Server verification returned non-success status: {statusResponse.Status}";
                _logger.LogWarning("Transaction UUID {TransactionUuid} server check returned status {Status}",
                    callback.TransactionUuid, statusResponse.Status);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during server-to-server status verification for UUID {TransactionUuid}", callback.TransactionUuid);
            result.IsSuccess = false;
            result.ErrorMessage = $"Server-to-server verification failed: {ex.Message}";
        }

        return result;
    }
}
