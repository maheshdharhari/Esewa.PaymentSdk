# eSewa Transaction Flows

This document visualizes the complete lifecycle, state transitions, and sequence diagrams for all supported payment flows in `Esewa.PaymentSdk`.

---

## 1. ePay v2 Web Checkout Flow

```mermaid
sequenceDiagram
    autonumber
    actor Customer as Customer (Browser)
    participant App as Merchant Backend (ASP.NET Core)
    participant SDK as Esewa.PaymentSdk
    participant eSewa as eSewa Gateway (ePay v2)

    Customer->>App: 1. Place Order / Initiate Checkout
    App->>SDK: 2. CreateEPayPaymentRequest(orderData)
    SDK->>SDK: 3. Compute HMAC-SHA256 signature
    SDK-->>App: 4. Generated form fields & AutoSubmitHtml
    App-->>Customer: 5. Render auto-submitting HTML form
    Customer->>eSewa: 6. Browser POST /api/epay/main/v2/form
    eSewa->>Customer: 7. Display payment UI (Login, OTP, MPIN)
    Customer->>eSewa: 8. Authorize payment
    eSewa-->>Customer: 9. 302 Redirect to merchant success_url?data=BASE64
    Customer->>App: 10. GET /payment/callback?data=BASE64
    App->>SDK: 11. DecodeCallback(data) & ValidateSignature()
    SDK-->>App: 12. Parsed EsewaCallbackResult (Verified signature)
    
    rect rgb(230, 245, 255)
    Note over App,eSewa: Authoritative Server-to-Server Verification
    App->>SDK: 13. VerifyTransactionStatusAsync(transactionUuid, totalAmount)
    SDK->>eSewa: 14. GET /api/epay/transaction/status/?product_code=...
    eSewa-->>SDK: 15. JSON: { status: "COMPLETE", ref_id: "000741X", ... }
    SDK-->>App: 16. EsewaStatusResponse (status == COMPLETE)
    end

    App->>App: 17. Transition Order to Paid (Idempotent update)
    App-->>Customer: 18. Render order confirmation screen
```

---

## 2. Intent Payment (Mobile App Deep Link) Flow

```mermaid
sequenceDiagram
    autonumber
    actor Customer as Mobile User
    participant App as Merchant App / PWA
    participant SDK as Esewa.PaymentSdk
    participant eSewaApp as eSewa Mobile App
    participant eSewaWeb as eSewa Web Gateway

    Customer->>App: 1. Select "Pay with eSewa App"
    App->>SDK: 2. GenerateIntentUrl(request)
    SDK-->>App: 3. Returns deep link (esewa://epay/...) & Web fallback URL
    App->>Customer: 4. Trigger intent launch with fallback
    alt eSewa App is Installed
        Customer->>eSewaApp: 5. Open native eSewa app with prefilled order
        eSewaApp->>Customer: 6. Biometric / MPIN confirmation
        Customer->>eSewaApp: 7. Authorize
        eSewaApp->>App: 8. Return to merchant app via App Link / Callback
    else App Not Installed
        Customer->>eSewaWeb: 5b. Fallback to web checkout URL
        eSewaWeb->>Customer: 6b. Complete standard web flow
    end
    App->>SDK: 9. VerifyTransactionStatusAsync(...)
    SDK-->>App: 10. Confirm payment finality
```

---

## 3. Token-Based Recurring / Fast Checkout Flow

```mermaid
sequenceDiagram
    autonumber
    actor Customer as Customer
    participant App as Merchant Backend
    participant SDK as Esewa.PaymentSdk
    participant eSewaToken as eSewa Partner API

    Customer->>App: 1. Request one-click payment
    App->>SDK: 2. InquireTokenLimitAsync(tokenRequestId)
    SDK->>eSewaToken: 3. GET /mobile/token/api/inquiry/{requestId} (Basic Auth)
    eSewaToken-->>SDK: 4. Account validity & limit details
    SDK-->>App: 5. Valid inquiry response
    App->>SDK: 6. ExecuteTokenPaymentAsync(token, amount, uuid)
    SDK->>eSewaToken: 7. POST /mobile/token/api/payment (Basic Auth)
    eSewaToken-->>SDK: 8. Payment response (status: SUCCESS, refId)
    SDK-->>App: 9. Payment confirmed
    App-->>Customer: 10. Order fulfilled instantly
```

---

## 4. Payment State Transitions

```mermaid
stateDiagram-v2
    [*] --> Initiated: Checkout Started
    Initiated --> Redirected: Browser posted to ePay form
    Redirected --> Canceled: User clicked cancel
    Redirected --> CallbackReceived: User completed authorization
    CallbackReceived --> VerifyingStatus: Server-to-server check invoked
    VerifyingStatus --> Complete: Status == COMPLETE
    VerifyingStatus --> Pending: Status == PENDING
    VerifyingStatus --> Ambiguous: Status == AMBIGUOUS
    VerifyingStatus --> Failed: Status == NOT_FOUND or Signature invalid
    Pending --> VerifyingStatus: Scheduled background poll
    Complete --> Refunded: Full or partial refund
    Canceled --> [*]
    Failed --> [*]
    Refunded --> [*]
    Complete --> [*]: Order Fulfilled
```
