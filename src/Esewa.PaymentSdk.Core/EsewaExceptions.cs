using System.Net;

namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Base exception for all eSewa SDK errors.
/// </summary>
public class EsewaException : Exception
{
    public EsewaException(string message) : base(message) { }
    public EsewaException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Thrown when validation of request parameters, configuration, or payload invariants fails.
/// </summary>
public class EsewaValidationException : EsewaException
{
    public EsewaValidationException(string message) : base(message) { }
    public EsewaValidationException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Thrown when HMAC-SHA256 signature generation or verification fails or is tampered with.
/// </summary>
public class EsewaSignatureException : EsewaException
{
    public EsewaSignatureException(string message) : base(message) { }
    public EsewaSignatureException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Thrown when an HTTP or API request to eSewa endpoints fails.
/// </summary>
public class EsewaApiException : EsewaException
{
    public HttpStatusCode? StatusCode { get; }
    public string? ResponseBody { get; }

    public EsewaApiException(string message, HttpStatusCode? statusCode = null, string? responseBody = null) 
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public EsewaApiException(string message, Exception innerException, HttpStatusCode? statusCode = null, string? responseBody = null) 
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }
}

/// <summary>
/// Thrown when an attempt is made to re-process an already finalized transaction (idempotency violation).
/// </summary>
public class EsewaDuplicateTransactionException : EsewaException
{
    public string TransactionUuid { get; }

    public EsewaDuplicateTransactionException(string transactionUuid, string message = "This transaction has already been processed.")
        : base(message)
    {
        TransactionUuid = transactionUuid;
    }
}
