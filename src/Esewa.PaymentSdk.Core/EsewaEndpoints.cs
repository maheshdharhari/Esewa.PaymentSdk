namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Authoritative endpoint URLs for official eSewa APIs.
/// </summary>
public static class EsewaEndpoints
{
    // Sandbox (RC / UAT) URLs
    public const string SandboxEPayBaseUrl = "https://rc-epay.esewa.com.np";
    public const string SandboxEPayCheckoutFormUrl = "https://rc-epay.esewa.com.np/api/epay/main/v2/form";
    public const string SandboxEPayStatusCheckUrl = "https://rc-epay.esewa.com.np/api/epay/transaction/status/";
    public const string SandboxTokenInquiryBaseUrl = "https://rc.esewa.com.np/mobile/token/api/inquiry";
    public const string SandboxTokenPaymentUrl = "https://rc.esewa.com.np/mobile/token/api/payment";

    // Production URLs
    public const string ProductionEPayBaseUrl = "https://epay.esewa.com.np";
    public const string ProductionEPayCheckoutFormUrl = "https://epay.esewa.com.np/api/epay/main/v2/form";
    public const string ProductionEPayStatusCheckUrl = "https://epay.esewa.com.np/api/epay/transaction/status/";
    public const string ProductionTokenInquiryBaseUrl = "https://esewa.com.np/mobile/token/api/inquiry";
    public const string ProductionTokenPaymentUrl = "https://esewa.com.np/mobile/token/api/payment";

    /// <summary>
    /// Gets the ePay v2 checkout form URL for the target environment.
    /// </summary>
    public static string GetEPayCheckoutFormUrl(EsewaEnvironment environment) =>
        environment == EsewaEnvironment.Production
            ? ProductionEPayCheckoutFormUrl
            : SandboxEPayCheckoutFormUrl;

    /// <summary>
    /// Gets the ePay v2 transaction status verification URL for the target environment.
    /// </summary>
    public static string GetEPayStatusCheckUrl(EsewaEnvironment environment) =>
        environment == EsewaEnvironment.Production
            ? ProductionEPayStatusCheckUrl
            : SandboxEPayStatusCheckUrl;

    /// <summary>
    /// Gets the Token inquiry URL for the target environment.
    /// </summary>
    public static string GetTokenInquiryUrl(EsewaEnvironment environment, string requestId) =>
        $"{(environment == EsewaEnvironment.Production ? ProductionTokenInquiryBaseUrl : SandboxTokenInquiryBaseUrl)}/{Uri.EscapeDataString(requestId)}";

    /// <summary>
    /// Gets the Token payment execution URL for the target environment.
    /// </summary>
    public static string GetTokenPaymentUrl(EsewaEnvironment environment) =>
        environment == EsewaEnvironment.Production
            ? ProductionTokenPaymentUrl
            : SandboxTokenPaymentUrl;
}
