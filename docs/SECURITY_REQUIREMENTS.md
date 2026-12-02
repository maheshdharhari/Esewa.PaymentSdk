# Security Requirements & Architecture

This document outlines the strict security specifications, threat mitigations, and compliance practices implemented within the `Esewa.PaymentSdk`.

---

## 1. Secret Key Management

- **Storage**: The merchant `SecretKey` and token credentials (`MerchantPassword`) MUST NEVER be hardcoded, logged, or checked into version control.
- **ASP.NET Core Configuration**: Load credentials via standard configuration providers (`IConfiguration`, Azure Key Vault, AWS Secrets Manager, or environment variables).
- **In-Memory Immutability**: `EsewaOptions` instances are bound as `IOptions<EsewaOptions>` and validated at startup using `ValidateDataAnnotations()` and `ValidateOnStart()`.

---

## 2. Timing-Attack Protection

When verifying signatures received from eSewa callbacks:
1. Standard string equality (`==` or `string.Equals`) terminates early on the first non-matching character, introducing variable latency measurable by attackers (timing attacks).
2. The SDK computes the expected HMAC-SHA256 signature and uses **constant-time byte comparison** via .NET's `System.Security.Cryptography.CryptographicOperations.FixedTimeEquals`:
   ```csharp
   byte[] computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
   byte[] receivedHash = Convert.FromBase64String(receivedSignatureBase64);
   bool isValid = CryptographicOperations.FixedTimeEquals(computedHash, receivedHash);
   ```

---

## 3. Canonical Message Construction

The HMAC hash depends strictly on the exact character sequence of keys, values, commas, and equals signs:
- Field names must follow `signed_field_names` strictly in sequence.
- Format: `field1=val1,field2=val2,field3=val3`
- No trailing spaces, no URI encoding in canonical messages, and no localized decimal separators (must always use invariant culture `.` for decimals).
- When validating callback responses, the raw string representation of numeric fields received in the callback is used without re-formatting to avoid formatting discrepancies (e.g. `"100.0"` vs `"100"`).

---

## 4. Idempotency & Replay Defense

- **Double-Credit Prevention**: eSewa redirect callbacks can be reloaded or resent by the customer.
- **Idempotency Store**: The SDK provides an `IIdempotencyStore` abstraction (with default in-memory and extensible distributed cache/database adapters) tracking processed `transaction_uuid` and `transaction_code`.
- **Status Check Verification**: The merchant system MUST NEVER transition an order to "Paid" based solely on the browser redirect callback. The backend MUST make a direct server-to-server HTTP request to the eSewa status verification endpoint (`/api/epay/transaction/status/`) before fulfilling any digital goods or services.

---

## 5. Sensitive Data Sanitization in Logging

- The SDK provides an `EsewaLoggingHandler` (a delegating HTTP handler) that intercepts outbound HTTP requests and inbound responses.
- Any headers containing credentials (e.g. `Authorization: Basic ...`) are automatically masked as `[REDACTED]`.
- Request/response payloads are redacted to remove sensitive fields such as `secret_key`, `password`, `token`, and `otp`.
