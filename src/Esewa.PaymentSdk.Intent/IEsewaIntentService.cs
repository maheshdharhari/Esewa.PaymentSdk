using Esewa.PaymentSdk.EPay.Models;

namespace Esewa.PaymentSdk.Intent;

/// <summary>
/// Service interface for generating eSewa mobile intent URLs, deep links, and web fallbacks.
/// </summary>
public interface IEsewaIntentService
{
    /// <summary>
    /// Generates mobile deep links (custom scheme &amp; Android intent) along with web fallback checkout forms.
    /// </summary>
    EsewaIntentResult CreateIntentPayment(EPayPaymentRequest request);
}
