# eSewa API Coverage Matrix

This matrix categorizes and documents every integration feature in the eSewa developer ecosystem ([developer.esewa.com.np](https://developer.esewa.com.np/)), along with its SDK implementation status, testing confidence, endpoint specifications, and operational requirements.

## Coverage Legend
- **IMPLEMENTED**: Fully implemented in `Esewa.PaymentSdk` with strongly-typed request/response models, automated validation, and retry logic.
- **TESTED**: Verified with automated unit and mock integration test suites, including signature validation against official test vectors.
- **REQUIRES_MERCHANT_CREDENTIALS**: Can only execute against live merchant contracts in production; default test vectors provided in UAT sandbox.
- **RESTRICTED_OR_UNAVAILABLE**: Merchant-specific API restricted by eSewa compliance/onboarding or requiring bilateral approval (e.g. merchant refund reversals).
- **DEPRECATED**: Legacy v1 endpoints obsolete or superseded by v2.
- **UNVERIFIED**: Documentation lacks complete schema or official test credentials in public sandbox.

---

## Detailed Matrix

| Feature / Service | eSewa Protocol / Version | Sandbox Endpoint | Production Endpoint | SDK Status | Classification | Notes & Requirements |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **ePay Checkout Form** | ePay v2 (Form POST) | `https://rc-epay.esewa.com.np/api/epay/main/v2/form` | `https://epay.esewa.com.np/api/epay/main/v2/form` | Implemented | `IMPLEMENTED`, `TESTED` | Full HTML auto-post generation, canonical message calculation, HMAC-SHA256 signature. |
| **Payment Status Check** | ePay v2 (REST GET) | `https://rc-epay.esewa.com.np/api/epay/transaction/status/` | `https://epay.esewa.com.np/api/epay/transaction/status/` | Implemented | `IMPLEMENTED`, `TESTED` | Query params: `product_code`, `total_amount`, `transaction_uuid`. Required for payment verification. |
| **Redirect Callback Decoding** | ePay v2 (Base64 GET) | Success / Failure URLs configured per checkout | Success / Failure URLs configured per checkout | Implemented | `IMPLEMENTED`, `TESTED` | Decodes `?data=<Base64Json>`, extracts signature, validates canonical response HMAC-SHA256 in constant time. |
| **Intent Mobile App Redirection** | Intent Routing v2 | Custom URI `esewa://` or Android `intent://` | Custom URI `esewa://` or Android `intent://` | Implemented | `IMPLEMENTED`, `TESTED` | Generates deep link with fallback to ePay web checkout; status checked via ePay status check API. |
| **Token Inquiry API** | Partner Token API | `https://rc.esewa.com.np/mobile/token/api/inquiry/{requestId}` | `https://esewa.com.np/mobile/token/api/inquiry/{requestId}` | Implemented | `IMPLEMENTED`, `REQUIRES_MERCHANT_CREDENTIALS` | HTTP Basic Auth with merchant client credentials; fetches partner account / inquiry details. |
| **Token Payment API** | Partner Token API | `https://rc.esewa.com.np/mobile/token/api/payment` | `https://esewa.com.np/mobile/token/api/payment` | Implemented | `IMPLEMENTED`, `REQUIRES_MERCHANT_CREDENTIALS` | Executes payment using tokenized credentials; returns transaction ID and status. |
| **Direct Merchant Refund** | Merchant Admin API | Restated under bilateral banking protocols | Restated under bilateral banking protocols | Documented Boundary | `RESTRICTED_OR_UNAVAILABLE` | eSewa does not offer an open self-service refund REST API for arbitrary ePay transactions without merchant banking approval. |
| **Legacy ePay v1** | ePay v1 (XML / Form) | `https://uat.esewa.com.np/epay/main` | `https://esewa.com.np/epay/main` | Superseded | `DEPRECATED` | Legacy MD5/plain form submission. All modern implementations must use ePay v2. |

---

## Default Sandbox Credentials

| Setting | Sandbox / UAT Value | Description |
| :--- | :--- | :--- |
| **Product Code** | `EPAYTEST` | Standard test merchant code |
| **Secret Key** | `8gBm/:&EnhH.1/q` | Official HMAC-SHA256 signature test secret |
| **Test eSewa ID** | `9800000000` / `9800000001` | Test consumer mobile wallet accounts |
| **Test Password** | `Nepal@123` | Wallet test password |
| **Test MPIN** | `1122` | Transaction MPIN |
| **Test OTP** | `123456` | Static sandbox one-time password |
