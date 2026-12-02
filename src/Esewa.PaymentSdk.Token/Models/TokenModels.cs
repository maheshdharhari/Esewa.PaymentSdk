using System.Text.Json.Serialization;

namespace Esewa.PaymentSdk.Token.Models;

/// <summary>
/// Response payload returned by eSewa Token Inquiry API.
/// </summary>
public class TokenInquiryResponse
{
    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("account_name")]
    public string? AccountName { get; set; }

    [JsonPropertyName("max_limit")]
    public decimal? MaxLimit { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; } = "NPR";

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonIgnore]
    public bool IsValid => string.Equals(Status, "SUCCESS", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(Status, "VALID", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public string RawJson { get; set; } = string.Empty;
}

/// <summary>
/// Parameters for executing a payment against a customer's authorized eSewa token.
/// </summary>
public class TokenPaymentRequest
{
    /// <summary>
    /// Authorized eSewa customer token.
    /// </summary>
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Amount to be debited in NPR.
    /// </summary>
    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    /// <summary>
    /// Merchant's unique transaction / order reference UUID.
    /// </summary>
    [JsonPropertyName("transaction_uuid")]
    public string TransactionUuid { get; set; } = string.Empty;

    /// <summary>
    /// Merchant Product Code.
    /// </summary>
    [JsonPropertyName("product_code")]
    public string? ProductCode { get; set; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Token))
            throw new Core.EsewaValidationException("Token cannot be empty.");
        if (Amount <= 0)
            throw new Core.EsewaValidationException("Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(TransactionUuid))
            throw new Core.EsewaValidationException("TransactionUuid cannot be empty.");
    }
}

/// <summary>
/// Response payload returned by eSewa Token Payment execution API.
/// </summary>
public class TokenPaymentResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("transaction_code")]
    public string? TransactionCode { get; set; }

    [JsonPropertyName("transaction_uuid")]
    public string? TransactionUuid { get; set; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonIgnore]
    public bool IsSuccess => string.Equals(Status, "SUCCESS", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(Status, "COMPLETE", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public string RawJson { get; set; } = string.Empty;
}
