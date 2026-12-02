using Esewa.PaymentSdk.EPay.Models;

namespace Esewa.PaymentSdk.Intent;

/// <summary>
/// Encapsulates the generated deep links and web fallback options for mobile eSewa intent execution.
/// </summary>
public class EsewaIntentResult
{
    /// <summary>
    /// Custom URI scheme for opening the eSewa mobile app (e.g., "esewa://epay/main?...").
    /// </summary>
    public string DeepLinkUrl { get; set; } = string.Empty;

    /// <summary>
    /// Android Intent URI with fallback package specification (e.g., "intent://...#Intent;scheme=esewa;package=com.f1soft.esewa;end").
    /// </summary>
    public string AndroidIntentUrl { get; set; } = string.Empty;

    /// <summary>
    /// Web fallback checkout form submission in case the customer does not have the native eSewa app installed.
    /// </summary>
    public EPayFormSubmission WebFallbackSubmission { get; set; } = null!;

    /// <summary>
    /// Transaction UUID.
    /// </summary>
    public string TransactionUuid { get; set; } = string.Empty;
}
