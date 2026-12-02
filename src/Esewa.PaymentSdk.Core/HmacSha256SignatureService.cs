using System.Security.Cryptography;
using System.Text;

namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Cryptographically secure implementation of eSewa HMAC-SHA256 signatures with constant-time equality checks.
/// </summary>
public class HmacSha256SignatureService : IEsewaSignatureService
{
    /// <inheritdoc />
    public string GenerateSignature(string canonicalMessage, string secretKey)
    {
        if (string.IsNullOrEmpty(canonicalMessage))
        {
            throw new EsewaSignatureException("Canonical message cannot be null or empty.");
        }

        if (string.IsNullOrEmpty(secretKey))
        {
            throw new EsewaSignatureException("Secret key cannot be null or empty.");
        }

        byte[] keyBytes = Encoding.UTF8.GetBytes(secretKey);
        byte[] messageBytes = Encoding.UTF8.GetBytes(canonicalMessage);

        using var hmac = new HMACSHA256(keyBytes);
        byte[] hashBytes = hmac.ComputeHash(messageBytes);
        return Convert.ToBase64String(hashBytes);
    }

    /// <inheritdoc />
    public string GenerateEPaySignature(string totalAmount, string transactionUuid, string productCode, string secretKey)
    {
        if (string.IsNullOrWhiteSpace(totalAmount))
            throw new EsewaValidationException("total_amount cannot be empty for signature.");
        if (string.IsNullOrWhiteSpace(transactionUuid))
            throw new EsewaValidationException("transaction_uuid cannot be empty for signature.");
        if (string.IsNullOrWhiteSpace(productCode))
            throw new EsewaValidationException("product_code cannot be empty for signature.");

        string canonicalMessage = $"total_amount={totalAmount},transaction_uuid={transactionUuid},product_code={productCode}";
        return GenerateSignature(canonicalMessage, secretKey);
    }

    /// <inheritdoc />
    public bool VerifySignature(string canonicalMessage, string receivedSignatureBase64, string secretKey)
    {
        if (string.IsNullOrWhiteSpace(canonicalMessage) ||
            string.IsNullOrWhiteSpace(receivedSignatureBase64) ||
            string.IsNullOrWhiteSpace(secretKey))
        {
            return false;
        }

        try
        {
            string cleaned = receivedSignatureBase64.Contains('%') 
                ? System.Net.WebUtility.UrlDecode(receivedSignatureBase64) 
                : receivedSignatureBase64;
            cleaned = cleaned.Trim().Replace(' ', '+');

            byte[] receivedBytes = Convert.FromBase64String(cleaned);

            byte[] keyBytes = Encoding.UTF8.GetBytes(secretKey);
            byte[] messageBytes = Encoding.UTF8.GetBytes(canonicalMessage);

            using var hmac = new HMACSHA256(keyBytes);
            byte[] expectedBytes = hmac.ComputeHash(messageBytes);

            return CryptographicOperations.FixedTimeEquals(expectedBytes, receivedBytes);
        }
        catch (FormatException)
        {
            // Received signature was not valid Base64
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public bool VerifyCallbackSignature(IReadOnlyDictionary<string, string> fields, string signedFieldNames, string receivedSignatureBase64, string secretKey)
    {
        if (fields == null || string.IsNullOrWhiteSpace(signedFieldNames))
        {
            return false;
        }

        var fieldKeys = signedFieldNames.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var parts = new List<string>(fieldKeys.Length);

        foreach (var key in fieldKeys)
        {
            if (fields.TryGetValue(key, out var val))
            {
                parts.Add($"{key}={val}");
            }
            else
            {
                // If a signed field is missing from dictionary, canonical reconstruction cannot match
                return false;
            }
        }

        string canonicalMessage = string.Join(",", parts);
        return VerifySignature(canonicalMessage, receivedSignatureBase64, secretKey);
    }
}
