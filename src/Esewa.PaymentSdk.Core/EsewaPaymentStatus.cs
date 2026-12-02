namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Status codes returned by eSewa payment gateway.
/// </summary>
public enum EsewaPaymentStatus
{
    /// <summary>
    /// Transaction completed successfully.
    /// </summary>
    Complete,

    /// <summary>
    /// Transaction is still pending processing or customer authorization.
    /// </summary>
    Pending,

    /// <summary>
    /// No transaction found with the specified parameters.
    /// </summary>
    NotFound,

    /// <summary>
    /// Transaction was canceled by customer.
    /// </summary>
    Canceled,

    /// <summary>
    /// Ambiguous transaction state requiring administrative reconciliation.
    /// </summary>
    Ambiguous,

    /// <summary>
    /// Transaction was fully refunded.
    /// </summary>
    FullRefund,

    /// <summary>
    /// Transaction was partially refunded.
    /// </summary>
    PartialRefund,

    /// <summary>
    /// Transaction processing failed.
    /// </summary>
    Failed,

    /// <summary>
    /// Unknown or unsupported status received from gateway.
    /// </summary>
    Unknown
}

/// <summary>
/// Helper extensions for parsing and converting <see cref="EsewaPaymentStatus"/>.
/// </summary>
public static class EsewaPaymentStatusExtensions
{
    /// <summary>
    /// Parses an eSewa status string into an <see cref="EsewaPaymentStatus"/> enum value.
    /// </summary>
    public static EsewaPaymentStatus ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return EsewaPaymentStatus.Unknown;
        }

        var normalized = status.Trim().ToUpperInvariant();
        return normalized switch
        {
            "COMPLETE" => EsewaPaymentStatus.Complete,
            "SUCCESS" => EsewaPaymentStatus.Complete,
            "PENDING" => EsewaPaymentStatus.Pending,
            "NOT_FOUND" or "NOTFOUND" => EsewaPaymentStatus.NotFound,
            "CANCELED" or "CANCELLED" => EsewaPaymentStatus.Canceled,
            "AMBIGUOUS" => EsewaPaymentStatus.Ambiguous,
            "FULL_REFUND" => EsewaPaymentStatus.FullRefund,
            "PARTIAL_REFUND" => EsewaPaymentStatus.PartialRefund,
            "FAILED" or "FAILURE" => EsewaPaymentStatus.Failed,
            _ => EsewaPaymentStatus.Unknown
        };
    }

    /// <summary>
    /// Converts an <see cref="EsewaPaymentStatus"/> to the canonical eSewa string.
    /// </summary>
    public static string ToGatewayString(this EsewaPaymentStatus status)
    {
        return status switch
        {
            EsewaPaymentStatus.Complete => "COMPLETE",
            EsewaPaymentStatus.Pending => "PENDING",
            EsewaPaymentStatus.NotFound => "NOT_FOUND",
            EsewaPaymentStatus.Canceled => "CANCELED",
            EsewaPaymentStatus.Ambiguous => "AMBIGUOUS",
            EsewaPaymentStatus.FullRefund => "FULL_REFUND",
            EsewaPaymentStatus.PartialRefund => "PARTIAL_REFUND",
            EsewaPaymentStatus.Failed => "FAILED",
            _ => "UNKNOWN"
        };
    }
}
