# Unsupported, Restricted, and Deprecated Features

To adhere strictly to professional software engineering standards, this SDK **never invents mock APIs or fabricates unverified endpoints**. This document details the eSewa capabilities that are intentionally excluded, marked as restricted, or deprecated, along with technical rationale.

---

## 1. Direct Merchant Refund REST API

- **Status**: `RESTRICTED_OR_UNAVAILABLE`
- **Rationale**: The official public developer documentation for eSewa ePay v2 does not expose an open, automated self-service HTTP REST endpoint for triggering customer refunds. Under Nepal Rastra Bank (NRB) payment gateway guidelines, merchant-initiated refunds require direct administrative merchant portal access, two-factor authentication, and banking partner reconciliation agreements.
- **SDK Boundary**: The SDK recognizes and properly deserializes `FULL_REFUND` and `PARTIAL_REFUND` status responses when checking payment status via `/api/epay/transaction/status/`. However, the SDK does not provide a fictitious `CreateRefundAsync` method that would fail against real eSewa servers.

---

## 2. Legacy ePay v1 Protocol

- **Status**: `DEPRECATED` / Superseded
- **Rationale**: ePay v1 (`https://uat.esewa.com.np/epay/main`) utilized legacy MD5 hashing and XML response formats. eSewa has marked v1 legacy in favor of ePay v2, which introduces HMAC-SHA256 signatures, Base64 JSON redirect payloads, and a modern JSON status verification endpoint.
- **SDK Boundary**: `Esewa.PaymentSdk` exclusively targets ePay v2 and does not implement legacy MD5 verification routines.

---

## 3. Direct Card Processing (Non-Wallet)

- **Status**: `RESTRICTED_OR_UNAVAILABLE`
- **Rationale**: Card payment options on eSewa checkout are hosted and managed directly inside eSewa's PCI-DSS compliant checkout portal. Merchants cannot directly submit raw credit/debit card numbers via eSewa API without specialized banking partner licenses.
- **SDK Boundary**: Customer card processing is handled natively inside the ePay v2 form checkout workflow without requiring merchant PCI compliance.

---

## 4. SMS-based Offline Settlement

- **Status**: `RESTRICTED_OR_UNAVAILABLE`
- **Rationale**: Offline SMS confirmation triggers operate over telecom SMPP channels for specific offline retail distributors, not internet web/API integrations.
- **SDK Boundary**: Out of scope for HTTP-based web/mobile applications.
