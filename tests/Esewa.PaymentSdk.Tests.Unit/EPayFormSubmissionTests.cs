using Esewa.PaymentSdk.EPay.Models;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EPayFormSubmissionTests
{
    [Fact]
    public void Constructor_NullCheckoutUrl_ThrowsArgumentNullException()
    {
        var act = () => new EPayFormSubmission(null!, new Dictionary<string, string>());
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_NullFields_ThrowsArgumentNullException()
    {
        var act = () => new EPayFormSubmission("https://rc-epay.esewa.com.np/api/epay/main/v2/form", null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToHtmlDocument_RendersFormActionAndHiddenFields()
    {
        const string checkoutUrl = "https://rc-epay.esewa.com.np/api/epay/main/v2/form";
        var fields = new Dictionary<string, string>
        {
            ["amount"] = "100",
            ["tax_amount"] = "0",
            ["total_amount"] = "100",
            ["transaction_uuid"] = "TX-FORM-TEST",
            ["product_code"] = "EPAYTEST",
            ["signature"] = "abc123sig=="
        };

        var submission = new EPayFormSubmission(checkoutUrl, fields);
        string html = submission.ToHtmlDocument("Custom Payment Title");

        html.Should().Contain("<!DOCTYPE html>");
        html.Should().Contain("<title>Custom Payment Title</title>");
        html.Should().Contain($"action=\"{checkoutUrl}\"");
        html.Should().Contain("method=\"POST\"");
        html.Should().Contain("onload=\"document.forms['esewaCheckoutForm'].submit();\"");

        foreach (var (key, value) in fields)
        {
            html.Should().Contain($"name=\"{key}\" value=\"{value}\"");
        }

        html.Should().Contain("<noscript>");
        html.Should().Contain("Continue to eSewa");
    }

    [Fact]
    public void ToHtmlDocument_EncodesHtmlSpecialCharactersInTitleAndFields()
    {
        const string checkoutUrl = "https://example.com/checkout";
        var fields = new Dictionary<string, string>
        {
            ["item_name"] = "Book <Edition & Special>"
        };

        var submission = new EPayFormSubmission(checkoutUrl, fields);
        string html = submission.ToHtmlDocument("Payment <Alert>");

        html.Should().Contain("<title>Payment &lt;Alert&gt;</title>");
        html.Should().Contain("value=\"Book &lt;Edition &amp; Special&gt;\"");
    }
}

