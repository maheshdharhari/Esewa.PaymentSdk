using System.Text;
using Esewa.PaymentSdk.EPay.Models;
using Microsoft.AspNetCore.Http;

namespace Esewa.PaymentSdk.AspNetCore;

/// <summary>
/// An <see cref="IResult"/> that writes the auto-submitting ePay HTML document directly to the HTTP response.
/// </summary>
public class EPayFormResult : IResult
{
    private readonly EPayFormSubmission _formSubmission;
    private readonly string _pageTitle;

    public EPayFormResult(EPayFormSubmission formSubmission, string pageTitle = "Redirecting to eSewa Secure Payment...")
    {
        _formSubmission = formSubmission ?? throw new ArgumentNullException(nameof(formSubmission));
        _pageTitle = pageTitle;
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.ContentType = "text/html; charset=utf-8";
        string html = _formSubmission.ToHtmlDocument(_pageTitle);
        byte[] bytes = Encoding.UTF8.GetBytes(html);
        await httpContext.Response.Body.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
    }
}
