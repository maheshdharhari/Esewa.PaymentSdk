using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Esewa.PaymentSdk.Core;
using Esewa.PaymentSdk.Token.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Esewa.PaymentSdk.Token;

/// <summary>
/// Client implementation for eSewa Token-based payments and partner inquiry.
/// </summary>
public class TokenPaymentClient : ITokenPaymentClient
{
    private readonly HttpClient _httpClient;
    private readonly EsewaOptions _options;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly ILogger<TokenPaymentClient> _logger;

    public TokenPaymentClient(
        HttpClient httpClient,
        IOptions<EsewaOptions> options,
        IIdempotencyStore idempotencyStore,
        ILogger<TokenPaymentClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _idempotencyStore = idempotencyStore ?? throw new ArgumentNullException(nameof(idempotencyStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private void ApplyAuthenticationHeaders(HttpRequestMessage request)
    {
        if (string.IsNullOrWhiteSpace(_options.TokenMerchantId) || string.IsNullOrWhiteSpace(_options.TokenMerchantPassword))
        {
            throw new EsewaValidationException("TokenMerchantId and TokenMerchantPassword must be configured to use Token API.");
        }

        string credentials = $"{_options.TokenMerchantId}:{_options.TokenMerchantPassword}";
        string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", encoded);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    /// <inheritdoc />
    public async Task<TokenInquiryResponse> InquireAsync(string requestId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            throw new EsewaValidationException("requestId cannot be empty.");
        }

        string inquiryUrl = EsewaEndpoints.GetTokenInquiryUrl(_options.Environment, requestId);
        _logger.LogInformation("Inquiring token for RequestId: {RequestId}", requestId);

        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, inquiryUrl);
        ApplyAuthenticationHeaders(requestMessage);

        using var responseMessage = await _httpClient.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);
        string responseBody = await responseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!responseMessage.IsSuccessStatusCode)
        {
            _logger.LogWarning("Token inquiry returned HTTP {StatusCode}. Body: {Body}", responseMessage.StatusCode, responseBody);
            throw new EsewaApiException($"Token inquiry failed with status {responseMessage.StatusCode}", responseMessage.StatusCode, responseBody);
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var inquiryResult = JsonSerializer.Deserialize<TokenInquiryResponse>(responseBody, options)
            ?? throw new EsewaApiException("Token inquiry response could not be deserialized.", responseMessage.StatusCode, responseBody);

        inquiryResult.RawJson = responseBody;
        return inquiryResult;
    }

    /// <inheritdoc />
    public async Task<TokenPaymentResponse> ExecutePaymentAsync(TokenPaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request.Validate();

        if (string.IsNullOrWhiteSpace(request.ProductCode))
        {
            request.ProductCode = _options.ProductCode;
        }

        // Check idempotency before executing direct debit
        bool alreadyProcessed = await _idempotencyStore.HasBeenProcessedAsync(request.TransactionUuid, cancellationToken).ConfigureAwait(false);
        if (alreadyProcessed)
        {
            throw new EsewaDuplicateTransactionException(request.TransactionUuid, $"Transaction {request.TransactionUuid} was already executed.");
        }

        string paymentUrl = EsewaEndpoints.GetTokenPaymentUrl(_options.Environment);
        _logger.LogInformation("Executing token payment for UUID: {TransactionUuid}, Amount: {Amount}", request.TransactionUuid, request.Amount);

        string requestJson = JsonSerializer.Serialize(request);
        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, paymentUrl)
        {
            Content = new StringContent(requestJson, Encoding.UTF8, "application/json")
        };
        ApplyAuthenticationHeaders(requestMessage);

        using var responseMessage = await _httpClient.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);
        string responseBody = await responseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!responseMessage.IsSuccessStatusCode)
        {
            _logger.LogWarning("Token payment returned HTTP {StatusCode}. Body: {Body}", responseMessage.StatusCode, responseBody);
            throw new EsewaApiException($"Token payment failed with status {responseMessage.StatusCode}", responseMessage.StatusCode, responseBody);
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var paymentResult = JsonSerializer.Deserialize<TokenPaymentResponse>(responseBody, options)
            ?? throw new EsewaApiException("Token payment response could not be deserialized.", responseMessage.StatusCode, responseBody);

        paymentResult.RawJson = responseBody;

        if (paymentResult.IsSuccess && !string.IsNullOrWhiteSpace(paymentResult.TransactionCode))
        {
            await _idempotencyStore.MarkAsProcessedAsync(request.TransactionUuid, paymentResult.TransactionCode, cancellationToken).ConfigureAwait(false);
        }

        return paymentResult;
    }
}
