using System.Text;
using Esewa.PaymentSdk.AspNetCore;
using Esewa.PaymentSdk.EPay.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EPayFormResultTests
{
    [Fact]
    public async Task ExecuteAsync_SetsContentTypeAndWritesHtmlToResponseBody()
    {
        var submission = new EPayFormSubmission("https://rc-epay.esewa.com.np/api/epay/main/v2/form", new Dictionary<string, string>
        {
            ["total_amount"] = "500",
            ["product_code"] = "EPAYTEST"
        });

        var result = new EPayFormResult(submission, "Custom Form Title");
        var context = new DefaultHttpContext();
        var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        await result.ExecuteAsync(context);

        context.Response.ContentType.Should().Be("text/html; charset=utf-8");
        responseBodyStream.Seek(0, SeekOrigin.Begin);
        string writtenHtml = Encoding.UTF8.GetString(responseBodyStream.ToArray());

        writtenHtml.Should().Contain("<title>Custom Form Title</title>");
        writtenHtml.Should().Contain("name=\"total_amount\" value=\"500\"");
        writtenHtml.Should().Contain("https://rc-epay.esewa.com.np/api/epay/main/v2/form");
    }
}

