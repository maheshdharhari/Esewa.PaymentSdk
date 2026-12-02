# Changelog

All notable changes to `Esewa.PaymentSdk` will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- **Documentation Site (`docs/`)**:
  - Added static documentation landing page (`docs/index.html`, `docs/styles.css`).
  - Added `CNAME` for custom domain hosting.

## [1.0.0] - 2026-10-27

### Added
- **Core SDK (`Esewa.PaymentSdk.Core`)**:
  - Full support for eSewa ePay v2 protocol specifications.
  - Cryptographically secure HMAC-SHA256 signature generator and verifier (`HmacSha256SignatureService`).
  - Constant-time verification (`CryptographicOperations.FixedTimeEquals`) to eliminate timing attack vectors.
  - Canonical message formatting for request and callback validation.
  - Sensitive credential masking in logs and query strings (`EsewaSanitizer`, `EsewaLoggingDelegatingHandler`).
  - In-memory thread-safe idempotency tracking (`IIdempotencyStore`, `InMemoryIdempotencyStore`).
  - Typed exceptions: `EsewaValidationException`, `EsewaSignatureException`, `EsewaApiException`, `EsewaDuplicateTransactionException`.
  - Multi-targeting for `.NET 10` and `.NET 8` LTS.
- **ePay Module (`Esewa.PaymentSdk.EPay`)**:
  - Strongly typed `EPayPaymentRequest` with 2-decimal paisa validation and absolute URL checks.
  - Standalone self-submitting HTML form builder (`EPayFormSubmission`) with noscript fallback.
  - Resilient redirect callback decoder (`EPayCallbackResult`) handling raw amounts, URL-encoded Base64, and padding.
  - Authoritative server-to-server transaction status client (`IEPayClient.CheckStatusAsync`) with automated exponential backoff retries.
  - Comprehensive verification pipeline (`VerifyAndFinalizeAsync`) combining signature verification, idempotency checks, and server status verification.
- **Mobile Intent Module (`Esewa.PaymentSdk.Intent`)**:
  - Deep link generation (`esewa://epay/main?...`).
  - Android Intent URI generation (`intent://...#Intent;scheme=esewa;package=com.f1soft.esewa;end`).
  - Graceful web fallback form generation for non-mobile or app-less clients.
- **Token Payment Module (`Esewa.PaymentSdk.Token`)**:
  - Partner token inquiry (`GET /mobile/token/api/inquiry/{requestId}`) via HTTP Basic Auth.
  - Tokenized direct payment execution (`POST /mobile/token/api/payment`) with idempotency protection.
- **ASP.NET Core Helpers (`Esewa.PaymentSdk.AspNetCore`)**:
  - Service registration extensions (`AddEsewaPaymentSdk`).
  - Endpoint route builder (`MapEsewaPaymentEndpoints`) for `/checkout`, `/callback`, `/status`, and `/intent`.
  - Direct HTTP HTML action result (`EPayFormResult`).
- **Tests & Samples**:
  - 38 unit tests and 8 integration tests with 100% pass rate across .NET 8 and .NET 10 runtimes.
  - Interactive sample Web API (`Esewa.Sample.WebApi`) with Swagger/OpenAPI documentation.
  - Full documentation suite (`API_COVERAGE_MATRIX.md`, `OFFICIAL_API_REFERENCE.md`, `TRANSACTION_FLOWS.md`, `SECURITY_REQUIREMENTS.md`, `UNSUPPORTED_OR_UNVERIFIED_FEATURES.md`).
