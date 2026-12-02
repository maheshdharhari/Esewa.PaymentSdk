using System.Globalization;
using Esewa.PaymentSdk.Core;

namespace Esewa.PaymentSdk.EPay.Models;

/// <summary>
/// Parameters required to initiate an ePay v2 checkout transaction.
/// </summary>
public class EPayPaymentRequest
{
    /// <summary>
    /// Base product or service amount (exclusive of taxes and charges).
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Tax amount (e.g. VAT). Defaults to 0.
    /// </summary>
    public decimal TaxAmount { get; set; } = 0;

    /// <summary>
    /// Product service charge (psc). Defaults to 0.
    /// </summary>
    public decimal ProductServiceCharge { get; set; } = 0;

    /// <summary>
    /// Product delivery charge (pdc). Defaults to 0.
    /// </summary>
    public decimal ProductDeliveryCharge { get; set; } = 0;

    /// <summary>
    /// Unique merchant order / transaction identifier.
    /// </summary>
    public string TransactionUuid { get; set; } = string.Empty;

    /// <summary>
    /// Optional override for merchant Product Code. If omitted, the default from <see cref="EsewaOptions"/> is used.
    /// </summary>
    public string? ProductCode { get; set; }

    /// <summary>
    /// Optional override for merchant success callback URL. If omitted, default from <see cref="EsewaOptions"/> is used.
    /// </summary>
    public string? SuccessUrl { get; set; }

    /// <summary>
    /// Optional override for merchant failure callback URL. If omitted, default from <see cref="EsewaOptions"/> is used.
    /// </summary>
    public string? FailureUrl { get; set; }

    /// <summary>
    /// Calculated total amount (Amount + TaxAmount + ProductServiceCharge + ProductDeliveryCharge).
    /// </summary>
    public decimal TotalAmount => Amount + TaxAmount + ProductServiceCharge + ProductDeliveryCharge;

    /// <summary>
    /// Validates all parameters according to eSewa rules.
    /// </summary>
    public void Validate()
    {
        if (Amount <= 0)
        {
            throw new EsewaValidationException($"Amount must be greater than zero. Received: {Amount}");
        }

        if (decimal.Round(Amount, 2) != Amount)
        {
            throw new EsewaValidationException($"Amount cannot have more than 2 decimal places. Received: {Amount}");
        }

        if (TaxAmount < 0)
        {
            throw new EsewaValidationException($"TaxAmount cannot be negative. Received: {TaxAmount}");
        }

        if (decimal.Round(TaxAmount, 2) != TaxAmount)
        {
            throw new EsewaValidationException($"TaxAmount cannot have more than 2 decimal places. Received: {TaxAmount}");
        }

        if (ProductServiceCharge < 0)
        {
            throw new EsewaValidationException($"ProductServiceCharge cannot be negative. Received: {ProductServiceCharge}");
        }

        if (decimal.Round(ProductServiceCharge, 2) != ProductServiceCharge)
        {
            throw new EsewaValidationException($"ProductServiceCharge cannot have more than 2 decimal places. Received: {ProductServiceCharge}");
        }

        if (ProductDeliveryCharge < 0)
        {
            throw new EsewaValidationException($"ProductDeliveryCharge cannot be negative. Received: {ProductDeliveryCharge}");
        }

        if (decimal.Round(ProductDeliveryCharge, 2) != ProductDeliveryCharge)
        {
            throw new EsewaValidationException($"ProductDeliveryCharge cannot have more than 2 decimal places. Received: {ProductDeliveryCharge}");
        }

        if (string.IsNullOrWhiteSpace(TransactionUuid))
        {
            throw new EsewaValidationException("TransactionUuid cannot be empty.");
        }

        if (TotalAmount <= 0)
        {
            throw new EsewaValidationException($"Calculated TotalAmount must be greater than zero. Received: {TotalAmount}");
        }
    }

    /// <summary>
    /// Builds the 11 standard form parameters required by the ePay v2 checkout form.
    /// Formats numbers using invariant culture without grouping separators.
    /// </summary>
    public Dictionary<string, string> BuildFormFields(
        string secretKey,
        IEsewaSignatureService signatureService,
        string effectiveProductCode,
        string effectiveSuccessUrl,
        string effectiveFailureUrl)
    {
        Validate();

        if (string.IsNullOrWhiteSpace(effectiveProductCode))
            throw new EsewaValidationException("Effective product code cannot be empty.");
        if (string.IsNullOrWhiteSpace(effectiveSuccessUrl))
            throw new EsewaValidationException("Success URL cannot be empty.");
        if (string.IsNullOrWhiteSpace(effectiveFailureUrl))
            throw new EsewaValidationException("Failure URL cannot be empty.");

        if (!Uri.TryCreate(effectiveSuccessUrl, UriKind.Absolute, out var successUri) ||
            (successUri.Scheme != Uri.UriSchemeHttp && successUri.Scheme != Uri.UriSchemeHttps))
            throw new EsewaValidationException($"SuccessUrl must be an absolute URL (e.g. 'https://merchant.com/callback'). Received: '{effectiveSuccessUrl}'");
        if (!Uri.TryCreate(effectiveFailureUrl, UriKind.Absolute, out var failureUri) ||
            (failureUri.Scheme != Uri.UriSchemeHttp && failureUri.Scheme != Uri.UriSchemeHttps))
            throw new EsewaValidationException($"FailureUrl must be an absolute URL (e.g. 'https://merchant.com/callback'). Received: '{effectiveFailureUrl}'");

        string amountStr = Amount.ToString("0.##", CultureInfo.InvariantCulture);
        string taxAmountStr = TaxAmount.ToString("0.##", CultureInfo.InvariantCulture);
        string pscStr = ProductServiceCharge.ToString("0.##", CultureInfo.InvariantCulture);
        string pdcStr = ProductDeliveryCharge.ToString("0.##", CultureInfo.InvariantCulture);
        string totalAmountStr = TotalAmount.ToString("0.##", CultureInfo.InvariantCulture);

        const string signedFieldNames = "total_amount,transaction_uuid,product_code";
        string signature = signatureService.GenerateEPaySignature(totalAmountStr, TransactionUuid, effectiveProductCode, secretKey);

        return new Dictionary<string, string>
        {
            ["amount"] = amountStr,
            ["tax_amount"] = taxAmountStr,
            ["total_amount"] = totalAmountStr,
            ["transaction_uuid"] = TransactionUuid,
            ["product_code"] = effectiveProductCode,
            ["product_service_charge"] = pscStr,
            ["product_delivery_charge"] = pdcStr,
            ["success_url"] = effectiveSuccessUrl,
            ["failure_url"] = effectiveFailureUrl,
            ["signed_field_names"] = signedFieldNames,
            ["signature"] = signature
        };
    }
}
