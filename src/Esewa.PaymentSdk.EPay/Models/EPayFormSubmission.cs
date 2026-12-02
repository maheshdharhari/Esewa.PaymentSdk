using System.Net;
using System.Text;

namespace Esewa.PaymentSdk.EPay.Models;

/// <summary>
/// Encapsulates the target gateway endpoint, form fields, and ready-to-render auto-post HTML for ePay checkout.
/// </summary>
public class EPayFormSubmission
{
    /// <summary>
    /// Target eSewa checkout URL (Sandbox or Production).
    /// </summary>
    public string CheckoutUrl { get; }

    /// <summary>
    /// The exact key-value form fields including the HMAC-SHA256 signature.
    /// </summary>
    public IReadOnlyDictionary<string, string> Fields { get; }

    public EPayFormSubmission(string checkoutUrl, IReadOnlyDictionary<string, string> fields)
    {
        CheckoutUrl = checkoutUrl ?? throw new ArgumentNullException(nameof(checkoutUrl));
        Fields = fields ?? throw new ArgumentNullException(nameof(fields));
    }

    /// <summary>
    /// Generates a standalone, secure, self-submitting HTML document that redirects the customer's browser to eSewa.
    /// Includes noscript fallback for accessibility.
    /// </summary>
    public string ToHtmlDocument(string pageTitle = "Redirecting to eSewa Secure Payment...")
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("    <meta charset=\"utf-8\" />");
        sb.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\" />");
        sb.AppendLine($"    <title>{WebUtility.HtmlEncode(pageTitle)}</title>");
        sb.AppendLine("    <style>");
        sb.AppendLine("        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; display: flex; align-items: center; justify-content: center; height: 100vh; margin: 0; background-color: #f7f9fa; color: #333; }");
        sb.AppendLine("        .redirect-card { text-align: center; background: white; padding: 2.5rem; border-radius: 12px; box-shadow: 0 4px 16px rgba(0,0,0,0.08); max-width: 420px; width: 90%; }");
        sb.AppendLine("        .spinner { border: 4px solid #f3f3f3; border-top: 4px solid #60bb46; border-radius: 50%; width: 44px; height: 44px; animation: spin 1s linear infinite; margin: 0 auto 1.5rem; }");
        sb.AppendLine("        @keyframes spin { 0% { transform: rotate(0deg); } 100% { transform: rotate(360deg); } }");
        sb.AppendLine("        .btn-submit { background-color: #60bb46; color: white; border: none; padding: 0.75rem 1.5rem; font-size: 1rem; border-radius: 6px; cursor: pointer; font-weight: 600; margin-top: 1rem; }");
        sb.AppendLine("    </style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body onload=\"document.forms['esewaCheckoutForm'].submit();\">");
        sb.AppendLine("    <div class=\"redirect-card\">");
        sb.AppendLine("        <div class=\"spinner\"></div>");
        sb.AppendLine("        <h2>Redirecting to eSewa</h2>");
        sb.AppendLine("        <p>Please wait while we transfer you securely to complete your payment.</p>");
        sb.AppendLine($"        <form id=\"esewaCheckoutForm\" name=\"esewaCheckoutForm\" action=\"{WebUtility.HtmlEncode(CheckoutUrl)}\" method=\"POST\">");

        foreach (var (key, value) in Fields)
        {
            sb.AppendLine($"            <input type=\"hidden\" name=\"{WebUtility.HtmlEncode(key)}\" value=\"{WebUtility.HtmlEncode(value)}\" />");
        }

        sb.AppendLine("            <button type=\"submit\" class=\"btn-submit\" id=\"btnContinue\" style=\"display: inline-block;\">Continue to eSewa</button>");
        sb.AppendLine("            <noscript>");
        sb.AppendLine("                <p>JavaScript is disabled in your browser. Click the button above to continue.</p>");
        sb.AppendLine("            </noscript>");
        sb.AppendLine("        </form>");
        sb.AppendLine("    </div>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }
}
