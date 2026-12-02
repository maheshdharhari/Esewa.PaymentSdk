using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Esewa.PaymentSdk.Core;

namespace Esewa.PaymentSdk.EPay.Models;

/// <summary>
/// Status response returned by the eSewa ePay v2 server-to-server transaction status verification endpoint.
/// </summary>
public class EPayStatusResponse
{
    [JsonPropertyName("product_code")]
    public string? ProductCode { get; set; }

    [JsonPropertyName("transaction_uuid")]
    public string? TransactionUuid { get; set; }

    /// <summary>
    /// Total amount authorized for the transaction.
    /// </summary>
    [JsonPropertyName("total_amount")]
    public JsonElement RawTotalAmountElement { get; set; }

    [JsonPropertyName("status")]
    public string? RawStatus { get; set; }

    /// <summary>
    /// eSewa reference code (ref_id or transaction_code).
    /// </summary>
    [JsonPropertyName("ref_id")]
    public string? RefId { get; set; }

    /// <summary>
    /// Alternate property for reference code in some gateway responses.
    /// </summary>
    [JsonPropertyName("transaction_code")]
    public string? TransactionCode { get; set; }

    /// <summary>
    /// Error message returned by gateway if request failed.
    /// </summary>
    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Resolves either RefId or TransactionCode.
    /// </summary>
    [JsonIgnore]
    public string? EffectiveRefId => !string.IsNullOrWhiteSpace(RefId) ? RefId : TransactionCode;

    /// <summary>
    /// Parsed total amount.
    /// </summary>
    [JsonIgnore]
    public decimal TotalAmount
    {
        get
        {
            if (RawTotalAmountElement.ValueKind == JsonValueKind.Number)
            {
                return RawTotalAmountElement.GetDecimal();
            }

            if (RawTotalAmountElement.ValueKind == JsonValueKind.String)
            {
                var str = RawTotalAmountElement.GetString()?.Replace(",", "");
                if (decimal.TryParse(str, NumberStyles.Number | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var val))
                {
                    return val;
                }
            }

            return 0m;
        }
    }

    /// <summary>
    /// Strongly-typed normalized transaction status.
    /// </summary>
    [JsonIgnore]
    public EsewaPaymentStatus Status => EsewaPaymentStatusExtensions.ParseStatus(RawStatus);

    /// <summary>
    /// Returns true if the transaction status is COMPLETE or SUCCESS.
    /// </summary>
    [JsonIgnore]
    public bool IsSuccess => Status == EsewaPaymentStatus.Complete;

    /// <summary>
    /// Returns true if the transaction is pending.
    /// </summary>
    [JsonIgnore]
    public bool IsPending => Status == EsewaPaymentStatus.Pending;

    /// <summary>
    /// Returns true if the transaction was canceled.
    /// </summary>
    [JsonIgnore]
    public bool IsCanceled => Status == EsewaPaymentStatus.Canceled;

    /// <summary>
    /// Raw JSON response body.
    /// </summary>
    [JsonIgnore]
    public string RawJson { get; set; } = string.Empty;
}
