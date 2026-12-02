using Esewa.PaymentSdk.Core;
using FluentAssertions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EsewaPaymentStatusTests
{
    [Theory]
    [InlineData("COMPLETE", EsewaPaymentStatus.Complete)]
    [InlineData("complete", EsewaPaymentStatus.Complete)]
    [InlineData("CoMpLeTe", EsewaPaymentStatus.Complete)]
    [InlineData("SUCCESS", EsewaPaymentStatus.Complete)]
    [InlineData("success", EsewaPaymentStatus.Complete)]
    [InlineData("PENDING", EsewaPaymentStatus.Pending)]
    [InlineData("pending", EsewaPaymentStatus.Pending)]
    [InlineData("NOT_FOUND", EsewaPaymentStatus.NotFound)]
    [InlineData("not_found", EsewaPaymentStatus.NotFound)]
    [InlineData("NOTFOUND", EsewaPaymentStatus.NotFound)]
    [InlineData("CANCELED", EsewaPaymentStatus.Canceled)]
    [InlineData("canceled", EsewaPaymentStatus.Canceled)]
    [InlineData("CANCELLED", EsewaPaymentStatus.Canceled)]
    [InlineData("cancelled", EsewaPaymentStatus.Canceled)]
    [InlineData("AMBIGUOUS", EsewaPaymentStatus.Ambiguous)]
    [InlineData("ambiguous", EsewaPaymentStatus.Ambiguous)]
    [InlineData("FULL_REFUND", EsewaPaymentStatus.FullRefund)]
    [InlineData("full_refund", EsewaPaymentStatus.FullRefund)]
    [InlineData("PARTIAL_REFUND", EsewaPaymentStatus.PartialRefund)]
    [InlineData("partial_refund", EsewaPaymentStatus.PartialRefund)]
    [InlineData("FAILED", EsewaPaymentStatus.Failed)]
    [InlineData("failed", EsewaPaymentStatus.Failed)]
    [InlineData("FAILURE", EsewaPaymentStatus.Failed)]
    [InlineData("unknown_xyz", EsewaPaymentStatus.Unknown)]
    [InlineData("", EsewaPaymentStatus.Unknown)]
    [InlineData("   ", EsewaPaymentStatus.Unknown)]
    [InlineData(null, EsewaPaymentStatus.Unknown)]
    public void ParseStatus_ParsesAllStatusesAndCasings(string? input, EsewaPaymentStatus expected)
    {
        var status = EsewaPaymentStatusExtensions.ParseStatus(input);
        status.Should().Be(expected);
    }

    [Theory]
    [InlineData(EsewaPaymentStatus.Complete, "COMPLETE")]
    [InlineData(EsewaPaymentStatus.Pending, "PENDING")]
    [InlineData(EsewaPaymentStatus.NotFound, "NOT_FOUND")]
    [InlineData(EsewaPaymentStatus.Canceled, "CANCELED")]
    [InlineData(EsewaPaymentStatus.Ambiguous, "AMBIGUOUS")]
    [InlineData(EsewaPaymentStatus.FullRefund, "FULL_REFUND")]
    [InlineData(EsewaPaymentStatus.PartialRefund, "PARTIAL_REFUND")]
    [InlineData(EsewaPaymentStatus.Failed, "FAILED")]
    [InlineData(EsewaPaymentStatus.Unknown, "UNKNOWN")]
    public void ToGatewayString_ReturnsCanonicalString(EsewaPaymentStatus status, string expected)
    {
        string result = status.ToGatewayString();
        result.Should().Be(expected);
    }
}

