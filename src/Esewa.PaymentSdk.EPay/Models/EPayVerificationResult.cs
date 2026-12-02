using Esewa.PaymentSdk.Core;

namespace Esewa.PaymentSdk.EPay.Models;

/// <summary>
/// Comprehensive outcome of verifying a callback redirect combined with server-to-server status verification.
/// </summary>
public class EPayVerificationResult
{
    /// <summary>
    /// True if the transaction signature is valid, server status is COMPLETE, and no validation errors occurred.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Decoded callback data received from browser redirect.
    /// </summary>
    public EPayCallbackResult? CallbackResult { get; set; }

    /// <summary>
    /// Authoritative server-to-server status check response from eSewa.
    /// </summary>
    public EPayStatusResponse? StatusResponse { get; set; }

    /// <summary>
    /// Normalized transaction status from authoritative server check.
    /// </summary>
    public EsewaPaymentStatus Status => StatusResponse?.Status ?? CallbackResult?.Status ?? EsewaPaymentStatus.Unknown;

    /// <summary>
    /// True if this transaction UUID was previously marked as processed in the idempotency store.
    /// </summary>
    public bool IsDuplicate { get; set; }

    /// <summary>
    /// Merchant transaction identifier.
    /// </summary>
    public string TransactionUuid { get; set; } = string.Empty;

    /// <summary>
    /// eSewa gateway reference code.
    /// </summary>
    public string? TransactionCode { get; set; }

    /// <summary>
    /// Description of failure if verification was unsuccessful.
    /// </summary>
    public string? ErrorMessage { get; set; }
}
