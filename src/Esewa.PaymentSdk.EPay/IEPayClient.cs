using Esewa.PaymentSdk.EPay.Models;

namespace Esewa.PaymentSdk.EPay;

/// <summary>
/// Client interface for official eSewa ePay v2 payment integration.
/// </summary>
public interface IEPayClient
{
    /// <summary>
    /// Prepares checkout form submission fields, signatures, and checkout endpoint for a payment request.
    /// </summary>
    EPayFormSubmission PreparePaymentForm(EPayPaymentRequest request);

    /// <summary>
    /// Generates a complete, self-submitting HTML document that posts to eSewa checkout.
    /// </summary>
    string GenerateAutoSubmitHtml(EPayPaymentRequest request);

    /// <summary>
    /// Decodes the Base64 data received in redirect callback and validates its HMAC-SHA256 signature.
    /// </summary>
    EPayCallbackResult ProcessCallback(string base64Data);

    /// <summary>
    /// Directly checks the transaction status with eSewa servers (authoritative server-to-server inquiry).
    /// </summary>
    Task<EPayStatusResponse> CheckStatusAsync(string transactionUuid, decimal totalAmount, string? productCode = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Comprehensive verification pipeline: decodes callback, verifies HMAC signature, checks idempotency,
    /// performs authoritative server-to-server status inquiry, and commits to idempotency store upon success.
    /// </summary>
    Task<EPayVerificationResult> VerifyAndFinalizeAsync(string base64CallbackData, CancellationToken cancellationToken = default);
}
