using Esewa.PaymentSdk.Token.Models;

namespace Esewa.PaymentSdk.Token;

/// <summary>
/// Client interface for official eSewa Token-based inquiry and payment operations.
/// </summary>
public interface ITokenPaymentClient
{
    /// <summary>
    /// Performs an inquiry on a token request to verify user authorization status and transaction limits.
    /// </summary>
    Task<TokenInquiryResponse> InquireAsync(string requestId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a direct debit payment against an authorized customer token.
    /// </summary>
    Task<TokenPaymentResponse> ExecutePaymentAsync(TokenPaymentRequest request, CancellationToken cancellationToken = default);
}
