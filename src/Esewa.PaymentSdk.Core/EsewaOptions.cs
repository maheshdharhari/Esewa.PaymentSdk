using System.ComponentModel.DataAnnotations;

namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Configuration options for connecting to eSewa payment services.
/// </summary>
public class EsewaOptions
{
    public const string ConfigurationSectionName = "Esewa";

    /// <summary>
    /// Target environment (Sandbox or Production). Default is Sandbox.
    /// </summary>
    public EsewaEnvironment Environment { get; set; } = EsewaEnvironment.Sandbox;

    /// <summary>
    /// Merchant Product Code assigned by eSewa. Default is UAT test code "EPAYTEST".
    /// </summary>
    [Required(ErrorMessage = "eSewa ProductCode is required.")]
    public string ProductCode { get; set; } = "EPAYTEST";

    /// <summary>
    /// Merchant Secret Key for HMAC-SHA256 signing. Default is UAT test key.
    /// </summary>
    [Required(ErrorMessage = "eSewa SecretKey is required.")]
    public string SecretKey { get; set; } = "8gBm/:&EnhH.1/q";

    /// <summary>
    /// Default merchant callback URL upon successful authorization.
    /// </summary>
    public string? SuccessUrl { get; set; }

    /// <summary>
    /// Default merchant callback URL upon canceled or failed authorization.
    /// </summary>
    public string? FailureUrl { get; set; }

    /// <summary>
    /// HTTP request timeout in seconds. Default is 30 seconds.
    /// </summary>
    [Range(5, 300, ErrorMessage = "TimeoutSeconds must be between 5 and 300.")]
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum retry attempts for transient HTTP failures. Default is 3.
    /// </summary>
    [Range(0, 5, ErrorMessage = "MaxRetryCount must be between 0 and 5.")]
    public int MaxRetryCount { get; set; } = 3;

    /// <summary>
    /// Merchant username / ID for Token API Basic Authentication (optional).
    /// </summary>
    public string? TokenMerchantId { get; set; }

    /// <summary>
    /// Merchant password / secret for Token API Basic Authentication (optional).
    /// </summary>
    public string? TokenMerchantPassword { get; set; }

    /// <summary>
    /// Validates the configuration values.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ProductCode))
        {
            throw new EsewaValidationException("eSewa ProductCode cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            throw new EsewaValidationException("eSewa SecretKey cannot be empty.");
        }
    }
}
