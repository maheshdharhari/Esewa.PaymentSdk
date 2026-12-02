namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Service responsible for constructing canonical messages and generating / verifying HMAC-SHA256 signatures.
/// </summary>
public interface IEsewaSignatureService
{
    /// <summary>
    /// Computes Base64-encoded HMAC-SHA256 signature for a raw canonical message.
    /// </summary>
    string GenerateSignature(string canonicalMessage, string secretKey);

    /// <summary>
    /// Computes the official ePay v2 checkout form signature.
    /// Message format: "total_amount={totalAmount},transaction_uuid={transactionUuid},product_code={productCode}"
    /// </summary>
    string GenerateEPaySignature(string totalAmount, string transactionUuid, string productCode, string secretKey);

    /// <summary>
    /// Verifies that a received Base64 signature matches the expected HMAC-SHA256 hash using constant-time comparison.
    /// </summary>
    bool VerifySignature(string canonicalMessage, string receivedSignatureBase64, string secretKey);

    /// <summary>
    /// Constructs canonical response message from dictionary fields based on signed_field_names and verifies the signature in constant time.
    /// </summary>
    bool VerifyCallbackSignature(IReadOnlyDictionary<string, string> fields, string signedFieldNames, string receivedSignatureBase64, string secretKey);
}
